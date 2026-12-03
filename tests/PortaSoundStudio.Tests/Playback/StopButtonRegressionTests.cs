using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Multimedia;
using PSS790Player.Core;
using PSS790Player.Models;
using PSS790Player.Services;
using Xunit;

namespace PSS790Player.Tests
{
    /// <summary>
    /// Regression tests for the Stop-button / playback-timer bugs:
    ///  - a late state snapshot after Stop resurrected IsPlaying=true and an old
    ///    CurrentTime, driving the UI timer out of sync;
    ///  - Stop() only waited 100ms for DryWetMidi to stop before MoveToStart(),
    ///    so the song could keep playing / restart;
    ///  - the PSS-680 full Note-Off sweep (~1300 events) ran on every first stop.
    ///
    /// Note on test (b): a mock DryWetMidi Playback that stays "running" for
    /// &gt;100ms cannot be injected — Playback is a concrete class created
    /// internally by MidiFile.GetPlayback(), with no seam to substitute it —
    /// so the authoritative-wait path is covered at the coordinator/epoch level
    /// instead: Stop() must silence and zero synchronously (RequestStop) and the
    /// actor-queued stop must then land and stay landed.
    /// </summary>
    public class StopButtonRegressionTests
    {
        private sealed class ThreadSafeMockDevice : IOutputDevice
        {
            private readonly object _lock = new();
            private readonly List<MidiEvent> _sentEvents = new();

            public event EventHandler<MidiEventSentEventArgs>? EventSent;

            public void SendEvent(MidiEvent midiEvent)
            {
                lock (_lock)
                {
                    _sentEvents.Add(midiEvent);
                }
                EventSent?.Invoke(this, new MidiEventSentEventArgs(midiEvent));
            }

            public List<MidiEvent> SnapshotEvents()
            {
                lock (_lock)
                {
                    return _sentEvents.ToList();
                }
            }

            public void Clear()
            {
                lock (_lock)
                {
                    _sentEvents.Clear();
                }
            }

            public void PrepareForEventsSending() { }
            public void Dispose() { }
        }

        // ~10s song at default tempo: note 60 on ch 0 at tick 0, note 64 on
        // ch 1 at tick 480 (~0.5s), both off at tick 9600/10080.
        private static MidiFile BuildTwoNoteSong()
        {
            var track = new TrackChunk(
                new NoteOnEvent((SevenBitNumber)60, (SevenBitNumber)100) { Channel = (FourBitNumber)0, DeltaTime = 0 },
                new NoteOnEvent((SevenBitNumber)64, (SevenBitNumber)100) { Channel = (FourBitNumber)1, DeltaTime = 480 },
                new NoteOffEvent((SevenBitNumber)60, (SevenBitNumber)0) { Channel = (FourBitNumber)0, DeltaTime = 9120 },
                new NoteOffEvent((SevenBitNumber)64, (SevenBitNumber)0) { Channel = (FourBitNumber)1, DeltaTime = 480 }
            );
            return new MidiFile(track) { TimeDivision = new TicksPerQuarterNoteTimeDivision(480) };
        }

        private static void WaitUntilPlaying(MidiPlayer player, int timeoutMs = 2000)
        {
            var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (!player.IsPlaying && DateTime.UtcNow < deadline)
            {
                Thread.Sleep(10);
            }
        }

        private static void WaitUntilStopped(MidiPlayer player, int timeoutMs = 2000)
        {
            var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (player.IsPlaying && DateTime.UtcNow < deadline)
            {
                Thread.Sleep(10);
            }
        }

        [Fact]
        public void MidiPlayer_Stop_SnapshotStaysStoppedAndZeroed_OnRepeatedReads()
        {
            using var player = new MidiPlayer();
            var mockDev = new ThreadSafeMockDevice();
            player.SetOutputDevice(mockDev);

            var states = new List<PlaybackStateEventArgs>();
            PlaybackStateEventArgs? playingArgs = null;
            player.PlaybackStateChanged += (_, e) =>
            {
                lock (states) { states.Add(e); }
                if (e.IsPlaying) playingArgs = e;
            };

            player.LoadMidi(BuildTwoNoteSong());
            player.Play();
            WaitUntilPlaying(player);
            Assert.True(player.IsPlaying);

            // Let the live clock advance and the progress timer emit a playing
            // snapshot carrying the current stop generation.
            Thread.Sleep(250);
            Assert.NotNull(playingArgs);
            Assert.Equal(player.StopGeneration, playingArgs!.StopGeneration);

            int genBeforeStop = player.StopGeneration;
            player.Stop();

            Assert.False(player.IsPlaying);
            Assert.False(player.IsPaused);
            Assert.Equal(TimeSpan.Zero, player.CurrentPosition);
            Assert.True(player.StopGeneration > genBeforeStop);

            // Late progress-timer ticks / NotifyState calls must not resurrect
            // the stopped state on repeated reads.
            lock (states) { states.Clear(); }
            Thread.Sleep(350);
            Assert.False(player.IsPlaying);
            Assert.False(player.IsPaused);
            Assert.Equal(TimeSpan.Zero, player.CurrentPosition);

            List<PlaybackStateEventArgs> afterStop;
            lock (states) { afterStop = states.ToList(); }
            Assert.DoesNotContain(afterStop, e => e.IsPlaying);
            Assert.All(afterStop, e => Assert.Equal(TimeSpan.Zero, e.CurrentTime));
        }

        [Fact]
        public void MidiPlayer_RequestStop_SilencesOutputImmediately_AndPlayRecovers()
        {
            using var player = new MidiPlayer();
            var mockDev = new ThreadSafeMockDevice();
            player.SetOutputDevice(mockDev);

            player.LoadMidi(BuildTwoNoteSong());
            player.Play();
            WaitUntilPlaying(player);
            Assert.True(player.IsPlaying);

            int genBefore = player.StopGeneration;
            mockDev.Clear();

            // Synchronous immediate stop: no actor queue, no MIDI sends.
            player.RequestStop();
            Assert.True(player.StopGeneration > genBefore);

            // The ch-1 note due at ~0.5s must never reach the device even
            // though the DryWetMidi clock is still running at this point.
            Thread.Sleep(800);
            Assert.DoesNotContain(
                mockDev.SnapshotEvents().OfType<NoteOnEvent>(),
                n => n.Channel == (FourBitNumber)1 && n.Velocity > 0);

            // A full Stop() then Play() recovers the transport (Play re-allows
            // output before starting).
            player.Stop();
            WaitUntilStopped(player);
            Assert.False(player.IsPlaying);
            Assert.Equal(TimeSpan.Zero, player.CurrentPosition);

            mockDev.Clear();
            player.Play();
            WaitUntilPlaying(player);
            Assert.True(player.IsPlaying);
            Thread.Sleep(150);
            Assert.Contains(
                mockDev.SnapshotEvents().OfType<NoteOnEvent>(),
                n => n.Channel == (FourBitNumber)0 && n.Velocity > 0);
            player.Stop();
            WaitUntilStopped(player);
            Assert.False(player.IsPlaying);
        }

        [Fact]
        public void PlaybackCoordinator_Stop_SilencesImmediatelyAndStaysStopped()
        {
            var store = new AppStateStore();
            using var devices = new HardwareDeviceService(store);
            using var library = new LibraryService(store);
            using var playback = new PlaybackCoordinator(store, devices, library);

            var mockDev = new ThreadSafeMockDevice();
            devices.Player.SetOutputDevice(mockDev);
            devices.Player.LoadMidi(BuildTwoNoteSong());
            devices.Player.Play();
            WaitUntilPlaying(devices.Player);
            Assert.True(devices.Player.IsPlaying);

            mockDev.Clear();
            int genBeforeStop = devices.Player.StopGeneration;
            playback.Stop();

            // Synchronous effects of RequestStop() inside Stop(): the stop
            // generation advances and the UI state is stopped/zeroed at once,
            // even before the actor-queued StopAsync() runs.
            Assert.True(devices.Player.StopGeneration > genBeforeStop);
            Assert.False(store.IsPlaying);
            Assert.Equal(0, store.CurrentSeconds);

            // The actor-queued stop then lands promptly and stays landed.
            WaitUntilStopped(devices.Player);
            Assert.False(devices.Player.IsPlaying);
            Assert.False(devices.Player.IsPaused);
            Assert.Equal(TimeSpan.Zero, devices.Player.CurrentPosition);

            // Immediate silence: the ch-1 note due at ~0.5s must never reach
            // the device, and no late snapshot may resurrect the UI timer.
            Thread.Sleep(700);
            Assert.DoesNotContain(
                mockDev.SnapshotEvents().OfType<NoteOnEvent>(),
                n => n.Channel == (FourBitNumber)1 && n.Velocity > 0);
            Assert.False(devices.Player.IsPlaying);
            Assert.False(store.IsPlaying);
            Assert.Equal(0, store.CurrentSeconds);

            // Transport still works after the stop.
            devices.Player.Play();
            WaitUntilPlaying(devices.Player);
            Assert.True(devices.Player.IsPlaying);
            devices.Player.Stop();
            WaitUntilStopped(devices.Player);
            Assert.False(devices.Player.IsPlaying);
        }

        [Fact]
        public void MidiPlayer_Pss680_FirstStopSkipsSweepAndArms_SecondStopKeepsArmed()
        {
            using var player = new MidiPlayer();
            player.ActiveModel = "pss680";
            var mockDev = new ThreadSafeMockDevice();
            player.SetOutputDevice(mockDev);

            player.LoadMidi(BuildTwoNoteSong());
            Assert.False(player.IsPanicSweepArmed);

            // First stop with no notes played: empty kill list, so the ~1300
            // event PSS-680 sweep is skipped and only armed for a repeat stop.
            player.Stop();
            Assert.True(player.IsPanicSweepArmed);

            // Second consecutive stop: still armed (the sweep itself runs on
            // real hardware here; a mock device is not a DryWetMidi
            // OutputDevice, so the sweep has no hardware port to send to and
            // the arming state machine is the observable behaviour).
            mockDev.Clear();
            player.Stop();
            Assert.True(player.IsPanicSweepArmed);

            // The full 16-channel panic controller cleanup must still be sent
            // on every stop, sweep or not (PSS-680: sustain/modulation reset;
            // CC 120/123 are skipped on PSS-680 by design, per its manual).
            var ccs = mockDev.SnapshotEvents().OfType<ControlChangeEvent>().ToList();
            Assert.Contains(ccs, c => c.Channel == (FourBitNumber)0 && c.ControlNumber == (SevenBitNumber)64 && c.ControlValue == (SevenBitNumber)0);
            Assert.Contains(ccs, c => c.Channel == (FourBitNumber)0 && c.ControlNumber == (SevenBitNumber)1 && c.ControlValue == (SevenBitNumber)0);

            // Play clears the arming.
            player.Play();
            Assert.False(player.IsPanicSweepArmed);
            player.Stop();
        }

        [Fact]
        public void MidiPlayer_Pss680_LoadMidiClearsPanicSweepArming()
        {
            using var player = new MidiPlayer();
            player.ActiveModel = "pss680";
            var mockDev = new ThreadSafeMockDevice();
            player.SetOutputDevice(mockDev);

            player.LoadMidi(BuildTwoNoteSong());
            player.Stop();
            Assert.True(player.IsPanicSweepArmed);

            player.LoadMidi(BuildTwoNoteSong());
            Assert.False(player.IsPanicSweepArmed);
        }
    }
}

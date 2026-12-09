using System;
using System.Collections.Generic;

namespace L0Demo
{
    public readonly struct L0BeatInfo
    {
        public readonly long beat;
        public readonly int beatInBar;
        public readonly bool downbeat;
        public readonly int section;
        public readonly double seconds;
        public readonly double at;

        public L0BeatInfo(long beat, int beatInBar, int section, double at)
        {
            this.beat = beat;
            this.beatInBar = beatInBar;
            downbeat = beatInBar == 0;
            this.section = section;
            seconds = L0ArcadeBeatClock.BeatSeconds;
            this.at = at;
        }
    }

    public readonly struct L0CurtainSchedule
    {
        public readonly long entryBeat;
        public readonly long bowBeat;
        public readonly long applauseBeat;
        public readonly long resultBeat;

        public L0CurtainSchedule(long entryBeat, long bowBeat, long applauseBeat, long resultBeat)
        {
            this.entryBeat = entryBeat;
            this.bowBeat = bowBeat;
            this.applauseBeat = applauseBeat;
            this.resultBeat = resultBeat;
        }
    }

    public sealed class L0ArcadeBeatClock
    {
        private sealed class Request
        {
            public Action<L0BeatInfo> callback;
            public int section;
            public long minBeat;
            public bool cancelled;
        }

        private sealed class Subscription : IDisposable
        {
            private readonly Request _request;
            private readonly List<Request> _requests;

            public Subscription(Request request, List<Request> requests)
            {
                _request = request;
                _requests = requests;
            }

            public void Dispose()
            {
                _request.cancelled = true;
                _requests.Remove(_request);
            }
        }

        public const double BeatSeconds = .625;
        public const double StartLeadSeconds = .095;
        public const int BeatsPerBar = 4;
        private readonly List<Request> _requests = new List<Request>();
        private readonly List<Request> _ready = new List<Request>();
        private double _time;
        private double _next;
        private long _beat;
        private int _barBeat;
        private int _section;
        private int _targetSection;
        private int _generation;
        private bool _running;
        private bool _paused;

        public event Action<L0BeatInfo> Beat;
        public bool Running => _running;
        public bool Paused => _paused;
        public double Time => _time;
        public int Section => _section;

        public void Start(int section = 1)
        {
            Stop();
            _section = _targetSection = Math.Max(1, Math.Min(3, section));
            _time = 0d;
            _next = StartLeadSeconds;
            _running = true;
        }

        public void SetSection(int section)
        {
            _targetSection = Math.Max(1, Math.Min(3, section));
        }

        public void SetPaused(bool paused) => _paused = paused;

        public IDisposable OnNextBeat(Action<L0BeatInfo> callback, int section = 0, long minBeat = 0)
        {
            if (callback == null) throw new ArgumentNullException(nameof(callback));
            var request = new Request { callback = callback, section = section, minBeat = minBeat };
            if (_running) _requests.Add(request);
            else request.cancelled = true;
            return new Subscription(request, _requests);
        }

        public void Advance(double delta)
        {
            if (!_running || _paused || delta <= 0d) return;
            _time += delta;
            while (_running && _next <= _time)
            {
                if (_section != _targetSection && _barBeat % BeatsPerBar == 0)
                {
                    _section = _targetSection;
                    _barBeat = 0;
                }
                var beat = new L0BeatInfo(++_beat, _barBeat % BeatsPerBar, _section, _next);
                int generation = _generation;
                _barBeat++;
                _next += BeatSeconds;
                _ready.Clear();
                foreach (var request in _requests)
                    if (beat.beat >= request.minBeat && (request.section == 0 || request.section == beat.section))
                        _ready.Add(request);
                foreach (var request in _ready) _requests.Remove(request);
                foreach (var request in _ready)
                    if (_running && generation == _generation && !request.cancelled) request.callback(beat);
                if (_running && generation == _generation) Beat?.Invoke(beat);
            }
        }

        public void Stop()
        {
            _running = false;
            _generation++;
            _paused = false;
            _requests.Clear();
            _beat = 0;
            _barBeat = 0;
        }

        public static L0CurtainSchedule CurtainCall(L0BeatInfo beat)
        {
            int advance = (int)Math.Ceiling((beat.beatInBar + 2d) / BeatsPerBar) * BeatsPerBar - beat.beatInBar;
            long bow = beat.beat + advance;
            long applause = bow + 1;
            return new L0CurtainSchedule(Math.Max(beat.beat + 1, bow - 2), bow, applause,
                applause + (long)Math.Ceiling(2.26d / BeatSeconds));
        }
    }
}

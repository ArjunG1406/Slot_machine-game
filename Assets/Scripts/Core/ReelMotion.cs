using System;

namespace SlotGame
{
    public enum ReelPhase { Idle, WindUp, Spin, Stop, Settle }

    public sealed class ReelMotionSettings
    {
        public float CellSize = 200f;
        public float Speed = 2500f;        // pixels per second at full speed
        public float AccelTime = 0.15f;    // ramp from standstill to full speed
        public float WindUpTime = 0.12f;
        public float WindUpDistance = 15f; // pixels the strip dips upward before it spins
        public float SettleTime = 0.15f;
        public float Overshoot = 12f;      // pixels the strip dips past its final position
    }

    /// <summary>
    /// The scroll math of one reel, free of Unity types so it can be tested.
    ///
    /// The strip has five cells: one above the window, three visible, one below.
    /// Cell k sits at row k-1. Symbols travel downward. When the scroll offset reaches one
    /// cell height, every symbol moves down one slot and a new symbol enters at the top.
    ///
    /// To stop, exactly four more symbols enter. They are queued as bottom, middle, top and
    /// one filler, so after the fourth the visible rows hold the decided result. The stop
    /// distance is chosen so the strip comes to rest exactly on the grid, with no snapping.
    /// </summary>
    public sealed class ReelMotion
    {
        public const int Rows = 3;
        public const int CellCount = Rows + 2;
        public const int PaylineCell = 2;      // cell index of the middle row
        private const int StopCells = 4;

        private readonly ReelMotionSettings _s;
        private readonly Func<int> _filler;
        private readonly int[] _cells = new int[CellCount];
        private readonly int[] _queue = new int[StopCells];
        private readonly int[] _result = new int[Rows];

        private float _t;
        private float _spinSeconds;
        private float _stopStart;
        private float _stopDistance;
        private float _stopTime;
        private int _shifted;

        public ReelPhase Phase { get; private set; }

        /// <summary>Downward scroll in pixels, 0 up to one cell height.</summary>
        public float Scroll { get; private set; }

        /// <summary>Extra vertical offset in pixels (positive = up) for wind-up and settle.</summary>
        public float Offset { get; private set; }

        /// <summary>Increases every time a symbol enters the strip.</summary>
        public int Version { get; private set; }

        public bool IsSpinning { get { return Phase != ReelPhase.Idle; } }

        /// <param name="initialRows">Symbols shown at rest: top, middle, bottom.</param>
        public ReelMotion(ReelMotionSettings settings, Func<int> filler, int[] initialRows)
        {
            if (settings == null) throw new ArgumentNullException("settings");
            if (filler == null) throw new ArgumentNullException("filler");
            if (initialRows == null || initialRows.Length != Rows)
                throw new ArgumentException("Three initial rows are required.", "initialRows");
            if (settings.CellSize <= 0f) throw new ArgumentException("CellSize must be above zero.");
            if (settings.Speed <= 0f) throw new ArgumentException("Speed must be above zero.");

            _s = settings;
            _filler = filler;
            _cells[0] = filler();
            for (int i = 0; i < Rows; i++) _cells[i + 1] = initialRows[i];
            _cells[CellCount - 1] = filler();
        }

        /// <summary>Symbol index shown in cell k (0 = hidden above, 1-3 = visible, 4 = hidden below).</summary>
        public int GetCell(int k)
        {
            return _cells[k];
        }

        /// <summary>Vertical centre of cell k, measured from the top edge of the window (downward is negative).</summary>
        public float CellCenterY(int k)
        {
            return -(k - 0.5f) * _s.CellSize - Scroll + Offset;
        }

        /// <param name="result">Symbols to land on: top, middle, bottom.</param>
        /// <param name="spinSeconds">Time at full speed before the stop begins.</param>
        public void Start(int[] result, float spinSeconds)
        {
            if (Phase != ReelPhase.Idle) throw new InvalidOperationException("Reel is already spinning.");
            if (result == null || result.Length != Rows) throw new ArgumentException("Three result rows are required.", "result");

            for (int i = 0; i < Rows; i++) _result[i] = result[i];
            _spinSeconds = Math.Max(spinSeconds, _s.AccelTime);
            Scroll = 0f;
            Offset = 0f;
            _t = 0f;
            Phase = ReelPhase.WindUp;
        }

        public void Update(float dt)
        {
            while (dt > 0f && Phase != ReelPhase.Idle)
            {
                switch (Phase)
                {
                    case ReelPhase.WindUp: dt = StepWindUp(dt); break;
                    case ReelPhase.Spin: dt = StepSpin(dt); break;
                    case ReelPhase.Stop: dt = StepStop(dt); break;
                    case ReelPhase.Settle: dt = StepSettle(dt); break;
                }
            }
        }

        // Advances _t toward duration and returns the unused part of dt.
        private float Consume(float dt, float duration, out bool done)
        {
            float remaining = duration - _t;
            if (remaining < 0f) remaining = 0f;
            done = dt >= remaining;
            float step = done ? remaining : dt;
            _t = done ? duration : _t + step;
            return dt - step;
        }

        private float StepWindUp(float dt)
        {
            bool done;
            float left = Consume(dt, _s.WindUpTime, out done);
            float u = _s.WindUpTime <= 0f ? 1f : _t / _s.WindUpTime;
            Offset = _s.WindUpDistance * (1f - (1f - u) * (1f - u)); // ease-out quad
            if (done)
            {
                Phase = ReelPhase.Spin;
                _t = 0f;
            }
            return left;
        }

        private float StepSpin(float dt)
        {
            bool done;
            float before = _t;
            float left = Consume(dt, _spinSeconds, out done);

            Scroll += Travelled(_t) - Travelled(before);
            while (Scroll >= _s.CellSize)
            {
                Scroll -= _s.CellSize;
                Shift(_filler());
            }

            // The wind-up dip fades out while the reel speeds up.
            float fade = _s.AccelTime <= 0f ? 1f : Math.Min(1f, _t / _s.AccelTime);
            Offset = _s.WindUpDistance * (1f - fade);

            if (done) BeginStop();
            return left;
        }

        // Distance covered after t seconds of spinning, with a linear speed ramp over AccelTime.
        private float Travelled(float t)
        {
            float a = _s.AccelTime;
            if (a <= 0f) return _s.Speed * t;
            if (t < a) return _s.Speed * t * t / (2f * a);
            return _s.Speed * (t - a * 0.5f);
        }

        private void BeginStop()
        {
            _stopStart = Scroll;
            _stopDistance = StopCells * _s.CellSize - Scroll;
            // Ease-out quad starts at speed 2*distance/time. Matching it to the spin speed
            // makes the hand-over seamless and fixes the stop duration (about 0.5 s).
            _stopTime = 2f * _stopDistance / _s.Speed;

            _queue[0] = _result[2];   // bottom enters first and travels furthest
            _queue[1] = _result[1];
            _queue[2] = _result[0];
            _queue[3] = _filler();    // ends hidden above the window
            _shifted = 0;
            _t = 0f;
            Phase = ReelPhase.Stop;
        }

        private float StepStop(float dt)
        {
            bool done;
            float left = Consume(dt, _stopTime, out done);

            if (done)
            {
                while (_shifted < StopCells) Shift(_queue[_shifted++]);
                Scroll = 0f;
                _t = 0f;
                Phase = ReelPhase.Settle;
                return left;
            }

            float u = _t / _stopTime;
            float travelled = _stopDistance * (1f - (1f - u) * (1f - u));
            float total = _stopStart + travelled;

            int due = Math.Min(StopCells, (int)Math.Floor(total / _s.CellSize));
            while (_shifted < due) Shift(_queue[_shifted++]);
            Scroll = _shifted >= StopCells ? 0f : total - _shifted * _s.CellSize;
            return left;
        }

        private float StepSettle(float dt)
        {
            bool done;
            float left = Consume(dt, _s.SettleTime, out done);
            if (done)
            {
                Offset = 0f;
                Scroll = 0f;
                Phase = ReelPhase.Idle;
                return left;
            }

            float u = _t / _s.SettleTime;
            Offset = -_s.Overshoot * (float)Math.Sin(Math.PI * u);
            return left;
        }

        private void Shift(int enteringSymbol)
        {
            for (int k = CellCount - 1; k > 0; k--) _cells[k] = _cells[k - 1];
            _cells[0] = enteringSymbol;
            Version++;
        }
    }
}

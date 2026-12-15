using System;

namespace SlotGame
{
    public enum LeverState { Rest, Dragging, Auto, Returning }

    /// <summary>
    /// The pull handle as a small state machine, free of Unity types.
    /// Angles are in degrees. The handle rests at restAngle and is pulled down to pulledAngle.
    /// It fires Triggered once when it passes 85 % of the way down, then re-arms after it
    /// has come back above 25 %. Releasing it lets a damped spring snap it back with a small bounce.
    /// </summary>
    public sealed class LeverModel
    {
        public const float TriggerPull = 0.85f;
        public const float RearmPull = 0.25f;

        private readonly float _rest;
        private readonly float _pulled;
        private float _angle;
        private float _velocity;
        private float _autoTime;
        private bool _armed = true;

        public float AutoDuration = 0.16f;
        public float Stiffness = 220f;
        public float Damping = 16f;

        public event Action Triggered;

        public LeverState State { get; private set; }
        public bool Locked { get; private set; }
        public float Angle { get { return _angle; } }

        /// <summary>0 at rest, 1 fully pulled. Overshoot while bouncing back is clamped away.</summary>
        public float Pull
        {
            get
            {
                float p = (_rest - _angle) / (_rest - _pulled);
                return p < 0f ? 0f : (p > 1f ? 1f : p);
            }
        }

        public LeverModel(float restAngle, float pulledAngle)
        {
            if (restAngle <= pulledAngle) throw new ArgumentException("restAngle must be above pulledAngle.");
            _rest = restAngle;
            _pulled = pulledAngle;
            _angle = restAngle;
        }

        /// <summary>Starts a drag. Refused while locked or while an automatic pull is running.</summary>
        public bool Grab()
        {
            if (Locked || State == LeverState.Auto) return false;
            State = LeverState.Dragging;
            _velocity = 0f;
            return true;
        }

        public void DragTo(float angle)
        {
            if (State != LeverState.Dragging) return;
            _angle = Math.Max(_pulled, Math.Min(_rest, angle));
            CheckTrigger();
        }

        public void Release()
        {
            if (State == LeverState.Dragging) State = LeverState.Returning;
        }

        /// <summary>Pulls the handle by itself, for a click or the keyboard.</summary>
        public bool AutoPull()
        {
            if (Locked || State == LeverState.Dragging || State == LeverState.Auto) return false;
            State = LeverState.Auto;
            _autoTime = 0f;
            _velocity = 0f;
            return true;
        }

        public void SetLocked(bool locked)
        {
            Locked = locked;
            if (locked && State == LeverState.Dragging) State = LeverState.Returning;
        }

        public void Update(float dt)
        {
            if (dt <= 0f) return;

            if (State == LeverState.Auto)
            {
                _autoTime += dt;
                float u = Math.Min(1f, _autoTime / AutoDuration);
                _angle = _rest + (_pulled - _rest) * (u * u);
                CheckTrigger();
                if (u >= 1f)
                {
                    State = LeverState.Returning;
                    _velocity = 0f;
                }
            }
            else if (State == LeverState.Returning)
            {
                int steps = (int)Math.Ceiling(dt / (1f / 120f));
                float h = dt / steps;
                for (int i = 0; i < steps; i++)
                {
                    float acceleration = Stiffness * (_rest - _angle) - Damping * _velocity;
                    _velocity += acceleration * h;
                    _angle += _velocity * h;
                }

                if (Math.Abs(_angle - _rest) < 0.05f && Math.Abs(_velocity) < 0.5f)
                {
                    _angle = _rest;
                    _velocity = 0f;
                    State = LeverState.Rest;
                }
            }

            if (Pull < RearmPull) _armed = true;
        }

        private void CheckTrigger()
        {
            if (Pull < RearmPull) _armed = true;
            if (!_armed || Pull < TriggerPull) return;

            _armed = false;
            Action handler = Triggered;
            if (handler != null) handler();
        }
    }
}

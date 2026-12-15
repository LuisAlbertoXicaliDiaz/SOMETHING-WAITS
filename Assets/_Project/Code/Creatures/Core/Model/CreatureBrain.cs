using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Decisiones de una criatura. C# puro y determinista con semilla: recibe percepciones y devuelve a dónde ir,
    /// a qué velocidad y qué hacer. No conoce escenas, red ni jugadores.
    /// </summary>
    public abstract class CreatureBrain
    {
        private CreatureAction pending;
        private (float acceleration, float braking)? beforeLunge;

        public CreatureState State { get; private set; }
        /// <summary>Por qué está en este estado (depuración).</summary>
        public string Reason { get; private set; } = "inicio";
        public float SecondsInState { get; private set; }
        public Vector3 Goal { get; protected set; }
        public float Speed { get; protected set; }
        /// <summary>Hacia dónde mirar cuando está parada (null = hacia donde avanza).</summary>
        public Vector3? Facing { get; protected set; }
        /// <summary>Presa a la que dirige el golpe.</summary>
        public ulong TargetId { get; protected set; }
        /// <summary>Presa escondida a la que ha descubierto al registrar su escondite.</summary>
        public ulong? Unmasked { get; protected set; }
        /// <summary>Rejilla por la que saldrá al viajar por los conductos.</summary>
        public Vector3 DuctExit { get; protected set; }
        /// <summary>m/s² al cambiar de velocidad.</summary>
        public float Acceleration { get; protected set; } = 16f;
        /// <summary>m/s² al pararse. Muy alto = se queda clavada en el sitio.</summary>
        public float Braking { get; protected set; } = 14f;
        /// <summary>Con las luces ahogadas solo se la distingue de muy cerca o alumbrándola.</summary>
        public virtual bool IsVeiled => false;

        /// <summary>Modo Pesadilla: empieza con todo lo que aprendería durante la partida. Por defecto no cambia nada.</summary>
        public virtual void StartAtFullStrength() { }
        /// <summary>Carrera en línea recta, sin rodear nada (null = anda por donde puede). La velocidad es <see cref="Speed"/>.</summary>
        public Vector3? Rush { get; protected set; }
        /// <summary>Zona que ocupa: centro y radio (w). Radio 0 = no tiene.</summary>
        public Vector4 Lair { get; protected set; }

        /// <summary>Marca del rastro a partir de la cual buscar la siguiente.</summary>
        public double TrailCursor { get; protected set; } = double.NegativeInfinity;
        public ulong? TrailScent { get; protected set; }

        /// <summary>Segundos que se alarga el aviso: lo que tarda la red en enseñárselo a la presa y en traer su respuesta. Lo fija el host.</summary>
        public float LatencyGrace { get; set; }

        /// <summary>Memoria de adaptación local de esta partida (D-10: nace vacía con cada cerebro).</summary>
        public CreatureAdaptationMemory Adaptation { get; private set; }

        /// <summary>Costumbres que va aprendiendo de esta gente (D-10: nace vacío con cada cerebro).</summary>
        public PreyPatterns Patterns { get; private set; }

        private bool striking, hasPendingDodge;
        private float pendingDodge;
        private Vector3 strikeLine, strikeAt;
        private ulong? unmaskedBefore;

        protected void InitAdaptation(CreatureDefinition definition, CreatureHabitat habitat, int seed = 0)
        {
            Patterns = new PreyPatterns(definition != null ? definition.Patterns : PatternSettings.Default, habitat, seed);
            var settings = definition != null ? definition.Adaptation : AdaptationSettings.Default;
            Adaptation = new CreatureAdaptationMemory(settings, habitat);
        }

        /// <summary>Reinicia la memoria aprendida durante la partida.</summary>
        public void ResetAdaptation()
        {
            Adaptation?.Reset();
            Patterns?.Reset();
            striking = false;
            hasPendingDodge = false;
            unmaskedBefore = null;
        }

        /// <summary>El host avisa de que un dardo la ha aturdido: sale de cualquier golpe o embestida a un estado seguro.</summary>
        public virtual void OnStunned()
        {
            striking = false;
            hasPendingDodge = false;
            Rush = null;
            Facing = null;
            Speed = 0f;
            Unmasked = null;
            TakeAction();
            if (State is CreatureState.Attack or CreatureState.Pounce)
                Enter(CreatureState.Recover, "aturdida por un dardo");
        }

        /// <summary>
        /// Preparando el golpe: avanza y corrige al principio, y se para en seco antes de soltarlo.
        /// Devuelve true cuando toca golpear.
        /// </summary>
        protected bool PrepareStrike(in Percepts p, CreatureDefinition d, float seconds)
        {
            beforeLunge ??= (Acceleration, Braking);
            Acceleration = Mathf.Max(Acceleration, 60f);
            Braking = Mathf.Max(Braking, 60f);
            bool tracking = p.SeesPrey && p.PreyId == TargetId && SecondsInState < seconds * d.LungeFraction;
            if (tracking) Facing = Goal = p.PreyPosition;
            Speed = tracking && p.PreyDistance > d.AttackDistance * 0.85f ? d.LungeSpeed : 0f;
            return SecondsInState >= seconds + LatencyGrace;
        }

        public void Tick(float dt, in Percepts percepts)
        {
            SecondsInState += dt;
            Adaptation?.Observe(dt, percepts);
            Patterns?.Observe(dt, percepts);
            Think(dt, percepts);
            LearnFrom(percepts);
        }

        /// <summary>De sus propios ataques: a quién ha sacado de un escondite y hacia qué lado se le han apartado.</summary>
        private void LearnFrom(in Percepts p)
        {
            if (Patterns == null) return;
            if (Unmasked.HasValue && Unmasked != unmaskedBefore) Patterns.NoteHidden(p.Self);
            unmaskedBefore = Unmasked;
            bool now = State is CreatureState.Attack or CreatureState.Pounce;
            if (now && !striking && p.SeesPrey)
            {
                striking = true;
                hasPendingDodge = false;
                strikeAt = p.PreyPosition;
                strikeLine = p.PreyPosition - p.Self;
                strikeLine.y = 0f;
                strikeLine.Normalize();
            }
            else if (!now && striking)
            {
                striking = false;
                bool canRecord = p.SeesPrey && State == CreatureState.Recover;
                float lateral = canRecord ? Vector3.Dot(p.PreyPosition - strikeAt, Right(strikeLine)) : 0f;
                if (pending == CreatureAction.Strike)
                {
                    // Esperar a OnStrikeResolved: solo es esquiva si el golpe falló.
                    hasPendingDodge = canRecord;
                    pendingDodge = lateral;
                }
                else if (canRecord)
                {
                    Patterns.NoteDodge(lateral);
                }
            }
        }

        private static Vector3 Right(Vector3 line) => new Vector3(line.z, 0f, -line.x);

        /// <summary>Corrige un salto o una embestida hacia el lado por el que suelen esquivar. Cambiar de lado la engaña.</summary>
        protected Vector3 LeadDodge(Vector3 self, Vector3 target)
        {
            if (Patterns == null) return target;
            Vector3 line = target - self;
            line.y = 0f;
            return target + Right(line.normalized) * (Patterns.DodgeSide * Patterns.Settings.DodgeLead);
        }

        protected abstract void Think(float dt, in Percepts p);

        /// <summary>El host informa de si el golpe alcanzó.</summary>
        public void OnStrikeResolved(bool hit)
        {
            if (hasPendingDodge)
            {
                hasPendingDodge = false;
                if (!hit) Patterns?.NoteDodge(pendingDodge);
            }
            HandleStrikeResolved(hit);
        }

        protected abstract void HandleStrikeResolved(bool hit);

        protected void Enter(CreatureState state, string reason)
        {
            State = state;
            if (beforeLunge.HasValue && state != CreatureState.Attack)
            {
                (Acceleration, Braking) = beforeLunge.Value;
                beforeLunge = null;
                Speed = 0f;
            }
            Reason = reason;
            SecondsInState = 0f;
        }

        protected void Do(CreatureAction action) => pending = action;

        public CreatureAction TakeAction()
        {
            var a = pending;
            pending = CreatureAction.None;
            return a;
        }
    }
}

namespace KujiKiri
{
    /// <summary>
    /// Represents the lifecycle states of the gesture recognition state machine.
    /// </summary>
    public enum GestureState
    {
        /// <summary>No gesture detected.</summary>
        None,

        /// <summary>Candidate gesture recognized, awaiting frame confirmation.</summary>
        Detecting,

        /// <summary>Gesture confirmed and being held.</summary>
        Holding,

        /// <summary>Gesture ended (transient state).</summary>
        Released,

        /// <summary>Same gesture blocked from re-triggering.</summary>
        Cooldown
    }
}

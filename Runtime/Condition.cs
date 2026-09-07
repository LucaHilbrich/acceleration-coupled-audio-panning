// Experiment conditions selected in the SessionController dropdown.
// The dropdown choices are generated from this enum (see SessionController.BuildConditionChoices).
public enum Condition
{
    Base,     // soundscape plays, no ducking
    Inertia,  // soundscape + acceleration ducking (ducks the SAME-side channel as the sideways acceleration)
}

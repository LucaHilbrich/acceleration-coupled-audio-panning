# Changelog

All notable changes to this package are documented in this file.

## [1.0.0] - 2026-09-07

### Added
- Initial release.
- `WwiseController` — ducks a soundscape's left/right gain (`Soundscape_L_Gain` /
  `Soundscape_R_Gain` RTPCs) from a mover's forward and lateral acceleration, and posts/stops the
  soundscape events. `Base` (no ducking) and `Inertia` (same-side lateral ducking) conditions.
- `SpeedControlledSplineMoverTangential` — spline mover with a linear speed ramp over the session,
  a per-position speed-shaping curve, and tangential orientation.
- `Demo` sample: a `SampleScene`, a `DemoDriver` that starts the run automatically,
  slimmed 1K demo assets, and Android (Quest) SoundBanks.

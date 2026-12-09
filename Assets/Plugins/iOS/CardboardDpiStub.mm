// The DPI calibration fork of the Cardboard plugin declares this function for every platform,
// but its iOS library (GfxPluginCardboard.a) does not contain it -> "Undefined symbol" when Xcode links.
// The calibration only does something on Android, so on iOS this empty version is enough.
extern "C" void CardboardUnity_setDpiScalingEnabled(bool enabled) {}

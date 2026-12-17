package com.phonebrowser.app.models

data class SettingsProfile(
    val deviceId: String,
    val deviceName: String,
    val textScale: Float = AppearanceLimits.MinScale,
    val colorTheme: ColorTheme = ColorTheme.Dark
)

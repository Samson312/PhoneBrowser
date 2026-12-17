package com.phonebrowser.app.models

import kotlin.math.roundToInt

enum class ColorTheme { Light, Dark, HighContrast }

data class Appearance(
    val textScale: Float,
    val colorTheme: ColorTheme
)

object AppearanceLimits {
    const val MinScale = 1f
    const val MaxScale = 2f
    const val Step = 0.1f

    fun clamp(scale: Float): Float =
        (scale.coerceIn(MinScale, MaxScale) * 10).roundToInt() / 10f
}

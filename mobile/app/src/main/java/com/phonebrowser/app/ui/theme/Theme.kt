package com.phonebrowser.app.ui.theme

import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.unit.Density
import com.phonebrowser.app.models.ColorTheme

private val LightColorScheme = lightColorScheme(
    primary = LightAccent,
    onPrimary = LightOnAccent,
    primaryContainer = LightAccentSubtle,
    onPrimaryContainer = LightTextPrimary,
    background = LightSurface,
    onBackground = LightTextPrimary,
    surface = LightSurface,
    onSurface = LightTextPrimary,
    onSurfaceVariant = LightTextSecondary,
    outline = LightControlBorder,
    error = LightErrorText
)

private val DarkColorScheme = darkColorScheme(
    primary = DarkAccent,
    onPrimary = DarkOnAccent,
    primaryContainer = DarkAccentSubtle,
    onPrimaryContainer = DarkTextPrimary,
    background = DarkSurface,
    onBackground = DarkTextPrimary,
    surface = DarkSurface,
    onSurface = DarkTextPrimary,
    onSurfaceVariant = DarkTextSecondary,
    outline = DarkControlBorder,
    error = DarkErrorText
)

private val HighContrastColorScheme = darkColorScheme(
    primary = HcAccent,
    onPrimary = HcOnAccent,
    primaryContainer = HcAccentSubtle,
    onPrimaryContainer = HcText,
    background = HcSurface,
    onBackground = HcText,
    surface = HcSurface,
    onSurface = HcText,
    onSurfaceVariant = HcText,
    outline = HcControlBorder,
    error = HcErrorText
)

// Dynamic color is deliberately not used: contrast has to be under our control,
// not derived from the user's wallpaper.
@Composable
fun PhoneBrowserMobileTheme(
    colorTheme: ColorTheme = ColorTheme.Light,
    textScale: Float = 1.0f,
    content: @Composable () -> Unit
) {
    val density = LocalDensity.current

    CompositionLocalProvider(
        LocalDensity provides Density(density.density, density.fontScale * textScale)
    ) {
        MaterialTheme(
            colorScheme = when (colorTheme) {
                ColorTheme.Light -> LightColorScheme
                ColorTheme.Dark -> DarkColorScheme
                ColorTheme.HighContrast -> HighContrastColorScheme
            },
            typography = Typography,
            content = content
        )
    }
}
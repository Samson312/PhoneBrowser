package com.phonebrowser.app.viewmodels

import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.phonebrowser.app.models.Appearance
import com.phonebrowser.app.models.AppearanceLimits
import com.phonebrowser.app.models.ColorTheme
import com.phonebrowser.app.services.appearance.AppearancePreview
import com.phonebrowser.app.storage.SettingsRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.launch
import timber.log.Timber
import java.io.IOException
import javax.inject.Inject
import kotlin.math.roundToInt

@HiltViewModel
class SettingsViewModel @Inject constructor(
    private val settingsRepository: SettingsRepository,
    private val appearancePreview: AppearancePreview
) : ViewModel() {
    var deviceName by mutableStateOf("")
        private set

    var textScale by mutableStateOf(AppearanceLimits.MinScale)
        private set

    var colorTheme by mutableStateOf(ColorTheme.Light)
        private set

    var errorMessage by mutableStateOf<String?>(null)
        private set

    val textScaleLabel: String
        get() = "${(textScale * 100).roundToInt()}%"

    val canIncreaseText: Boolean
        get() = textScale < AppearanceLimits.MaxScale

    val canDecreaseText: Boolean
        get() = textScale > AppearanceLimits.MinScale

    init {
        viewModelScope.launch {
            val settings = settingsRepository.settingsFlow.first()
            deviceName = settings.deviceName
            textScale = settings.textScale
            colorTheme = settings.colorTheme
        }
    }

    override fun onCleared() {
        appearancePreview.clear()
    }

    fun onDeviceNameChange(value: String) {
        deviceName = value
        errorMessage = null
    }

    fun changeTextScale(delta: Float) {
        textScale = AppearanceLimits.clamp(textScale + delta)
        previewAppearance()
    }

    fun onColorThemeChange(theme: ColorTheme) {
        colorTheme = theme
        previewAppearance()
    }

    fun discard(onDiscarded: () -> Unit) {
        appearancePreview.clear()
        onDiscarded()
    }

    fun save(onSaved: () -> Unit) {
        if (deviceName.isBlank()) {
            errorMessage = "Podaj nazwę telefonu"
            return
        }
        viewModelScope.launch {
            try {
                settingsRepository.saveSettings(deviceName.trim(), textScale, colorTheme)
                appearancePreview.clear()
                onSaved()
            } catch (e: IOException) {
                Timber.e(e, "Failed to save settings")
                errorMessage = "Nie udało się zapisać ustawień. Spróbuj ponownie."
            }
        }
    }

    private fun previewAppearance() =
        appearancePreview.set(Appearance(textScale, colorTheme))
}
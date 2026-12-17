package com.phonebrowser.app.services.appearance

import com.phonebrowser.app.models.Appearance
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import javax.inject.Inject
import javax.inject.Singleton

@Singleton
class AppearancePreview @Inject constructor() {
    private val _override = MutableStateFlow<Appearance?>(null)
    val override: StateFlow<Appearance?> = _override

    fun set(appearance: Appearance) {
        _override.value = appearance
    }

    fun clear() {
        _override.value = null
    }
}
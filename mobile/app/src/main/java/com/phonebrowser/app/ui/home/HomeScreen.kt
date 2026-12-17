package com.phonebrowser.app.ui.home

import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.height
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.hilt.lifecycle.viewmodel.compose.hiltViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.phonebrowser.app.ui.components.ScreenLayout
import com.phonebrowser.app.ui.components.SecondaryButton
import com.phonebrowser.app.viewmodels.HomeViewModel

@Composable
fun HomeScreen(
    onOpenSettings: () -> Unit,
    viewModel: HomeViewModel = hiltViewModel()
) {
    val settings by viewModel.settings.collectAsStateWithLifecycle()

    ScreenLayout(
        topBar = {
            Text(
                text = "Telefon jest gotowy",
                style = MaterialTheme.typography.bodyLarge
            )
        },
        bottomBar = {
            SecondaryButton(
                text = "Ustawienia",
                onClick = onOpenSettings
            )
        }
    ) {
        Text(
            text = settings?.deviceName ?: "Telefon",
            style = MaterialTheme.typography.headlineLarge,
            textAlign = TextAlign.Center
        )
        Spacer(Modifier.height(18.dp))
        Text(
            text = "Teraz otwórz aplikację na komputerze. Wybierz na niej ten telefon, aby połączyć urządzenia.",
            style = MaterialTheme.typography.bodyLarge,
            textAlign = TextAlign.Center
        )
    }
}
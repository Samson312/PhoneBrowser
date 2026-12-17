package com.phonebrowser.app.ui.settings

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.text.KeyboardActions
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.input.ImeAction
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.hilt.lifecycle.viewmodel.compose.hiltViewModel
import com.phonebrowser.app.models.AppearanceLimits
import com.phonebrowser.app.models.ColorTheme
import com.phonebrowser.app.ui.components.ChoiceButton
import com.phonebrowser.app.ui.components.PrimaryButton
import com.phonebrowser.app.ui.components.ScreenLayout
import com.phonebrowser.app.ui.components.SecondaryButton
import com.phonebrowser.app.viewmodels.SettingsViewModel

@Composable
fun SettingsScreen(
    onClose: () -> Unit,
    viewModel: SettingsViewModel = hiltViewModel()
) {
    ScreenLayout(
        topBar = {
            Text(
                text = "Ustawienia",
                style = MaterialTheme.typography.headlineLarge,
                textAlign = TextAlign.Center
            )
        },
        bottomBar = {
            PrimaryButton(
                text = "Zapisz i wróć",
                onClick = { viewModel.save(onClose) }
            )
            Spacer(Modifier.height(12.dp))
            SecondaryButton(
                text = "Anuluj",
                onClick = { viewModel.discard(onClose) }
            )
        }
    ) {
        SectionLabel("Nazwa telefonu")
        OutlinedTextField(
            value = viewModel.deviceName,
            onValueChange = viewModel::onDeviceNameChange,
            isError = viewModel.errorMessage != null,
            singleLine = true,
            textStyle = MaterialTheme.typography.bodyLarge,
            keyboardOptions = KeyboardOptions(imeAction = ImeAction.Done),
            keyboardActions = KeyboardActions(onDone = { viewModel.save(onClose) }),
            modifier = Modifier.fillMaxWidth()
        )
        viewModel.errorMessage?.let { error ->
            Spacer(Modifier.height(4.dp))
            Text(error, color = MaterialTheme.colorScheme.error)
        }

        Spacer(Modifier.height(30.dp))
        SectionLabel("Rozmiar tekstu")
        Row(
            modifier = Modifier.fillMaxWidth(),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.spacedBy(12.dp)
        ) {
            SecondaryButton(
                text = "−",
                onClick = { viewModel.changeTextScale(-AppearanceLimits.Step) },
                enabled = viewModel.canDecreaseText,
                modifier = Modifier
                    .weight(1f)
            )
            Text(
                text = viewModel.textScaleLabel,
                style = MaterialTheme.typography.titleLarge,
                textAlign = TextAlign.Center,
                modifier = Modifier.weight(1f)
            )
            SecondaryButton(
                text = "+",
                onClick = { viewModel.changeTextScale(AppearanceLimits.Step) },
                enabled = viewModel.canIncreaseText,
                modifier = Modifier
                    .weight(1f)
            )
        }

        Spacer(Modifier.height(30.dp))
        SectionLabel("Motyw kolorystyczny")
        ColorTheme.entries.forEach { theme ->
            ChoiceButton(
                text = theme.label(),
                selected = viewModel.colorTheme == theme,
                onClick = { viewModel.onColorThemeChange(theme) }
            )
            Spacer(Modifier.height(8.dp))
        }
        Spacer(Modifier.height(12.dp))
    }
}

@Composable
private fun SectionLabel(text: String) {
    Text(
        text = text,
        style = MaterialTheme.typography.titleLarge,
        modifier = Modifier
            .fillMaxWidth()
            .padding(bottom = 8.dp)
    )
}

private fun ColorTheme.label(): String = when (this) {
    ColorTheme.Light -> "Jasny"
    ColorTheme.Dark -> "Ciemny"
    ColorTheme.HighContrast -> "Wysoki kontrast"
}
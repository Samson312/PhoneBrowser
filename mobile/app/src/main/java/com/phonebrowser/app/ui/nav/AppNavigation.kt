package com.phonebrowser.app.ui.nav

import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.hilt.lifecycle.viewmodel.compose.hiltViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.navigation.NavHostController
import androidx.navigation.compose.rememberNavController
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import com.phonebrowser.app.ui.connected.ConnectedScreen
import com.phonebrowser.app.ui.home.HomeScreen
import com.phonebrowser.app.ui.initialConfig.InitialConfigScreen
import com.phonebrowser.app.ui.pairing.PairingScreen
import com.phonebrowser.app.ui.permissions.PhotoPermissionScreen
import com.phonebrowser.app.ui.settings.SettingsScreen
import com.phonebrowser.app.viewmodels.AppViewModel

@Composable
fun AppNavigation(
    modifier: Modifier = Modifier,
    navController: NavHostController = rememberNavController(),
    appViewModel: AppViewModel = hiltViewModel()
)
{
    val incomingRequest by appViewModel.incomingRequest.collectAsStateWithLifecycle()
    val hasProfile by appViewModel.hasProfile.collectAsStateWithLifecycle()
    val isConnected by appViewModel.isConnected.collectAsStateWithLifecycle()

    LaunchedEffect(incomingRequest) {
        if(incomingRequest != null){
            navController.navigate(Route.Pairing.route)
        }
    }

    if (hasProfile == null) return

    LaunchedEffect(isConnected, hasProfile) {
        if(hasProfile != true) return@LaunchedEffect

        if(isConnected){
            navController.navigate(Route.Connected.route) {
                popUpTo(Route.Home.route) { inclusive = true }
                launchSingleTop = true
            }
        } else if (navController.currentDestination?.route == Route.Connected.route) {
            navController.navigate(Route.Home.route) {
                popUpTo(Route.Connected.route) { inclusive = true }
            }
        }
    }

    NavHost(
        navController = navController,
        startDestination = when {
            appViewModel.needsPhotoPermissionScreen -> Route.PhotoPermission.route
            hasProfile == true -> Route.Home.route
            else -> Route.InitialConfig.route
        },
        modifier = modifier,
    ){
        composable(Route.PhotoPermission.route) {
            PhotoPermissionScreen(onGranted = {
               navController.navigate(
                   if (hasProfile == true) Route.Home.route else Route.InitialConfig.route
               ) {
                   popUpTo(Route.PhotoPermission.route) { inclusive = true }
               }
            })
        }

        composable(Route.InitialConfig.route) {
            InitialConfigScreen(onSaved = {
                navController.navigate(Route.Home.route) {
                        popUpTo(Route.InitialConfig.route) { inclusive = true }
                    }
                }
            )
        }

        composable(Route.Home.route) {
            HomeScreen(onOpenSettings = {navController.navigate(Route.Settings.route) })
        }

        composable(Route.Settings.route){
            SettingsScreen(onClose = {navController.popBackStack() })
        }

        composable(Route.Pairing.route) {
            PairingScreen(onHandled = { navController.popBackStack() })
        }

        composable(Route.Connected.route) { ConnectedScreen() }
    }
}
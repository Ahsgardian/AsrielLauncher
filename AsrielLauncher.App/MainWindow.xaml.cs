using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using AsrielLauncher.Core;
using AsrielLauncher.Services;

namespace AsrielLauncher.App
{
    public partial class MainWindow : Window 
    {
        private readonly LuaConfigService _luaConfigService = new();
        private readonly ObservableCollection<LuaVariable> _activeLuaVariables = new();
        private SteamGame? _selectedGame;

        public MainWindow()
        {
            InitializeComponent();

            // 1. Enlazamos la colección reactiva al elemento visual de la UI 
            // (Asegúrate de que 'LuaVariablesList' coincida con el x:Name de tu ListView o ItemsControl en el XAML)
            // LuaVariablesList.ItemsSource = _activeLuaVariables;
        }

// Manejador de eventos para guardar la configuración de Lua
        private void BtnSaveLuaConfig_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_activeLuaVariables.Count == 0)
                {
                    MessageBox.Show("No hay variables de configuración para guardar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Agrupamos las variables por la ruta del archivo de configuración al que pertenecen
                var variablesByFile = _activeLuaVariables.GroupBy(v => v.FilePath);

                foreach (var group in variablesByFile)
                {
                    string filePath = group.Key;
                    if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                    {
                        continue;
                    }

                    // Leemos el contenido actual del archivo .lua
                    string content = File.ReadAllText(filePath);

                    // Reemplazamos los valores antiguos por los nuevos modificados en la interfaz
                    foreach (var variable in group)
                    {
                        // Expresión regular para buscar la definición de la variable en Lua (ej. local damage_multiplier = 2.5)
                        string pattern = $@"\b(local\s+)?({variable.Name}\s*=\s*)([^\r\n]+)";
                        content = System.Text.RegularExpressions.Regex.Replace(content, pattern, $"$1$2{variable.Value}");
                    }

                    // Sobrescribimos el archivo con los cambios aplicados
                    File.WriteAllText(filePath, content);
                }

                MessageBox.Show("¡Configuración de Lua guardada con éxito!", "Guardado completado", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ocurrió un error al guardar los archivos: {ex.Message}", "Error de guardado", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

// Manejador de eventos para el botón de restablecer la configuración de Lua
        private void BtnResetLuaConfig_Click(object sender, RoutedEventArgs e)
        {
            // Opción 1: Si deseas recargar los archivos de configuración originales del juego seleccionado
            if (_selectedGame != null)
            {
                OnGameSelected(_selectedGame);
            }
            
            // Opción 2 (Alternativa): Si prefieres restaurar los valores originales de las variables actuales:
            /*
            foreach (var variable in _activeLuaVariables)
            {
                variable.Value = variable.OriginalValue;
            }
            */
        }

// Manejador de eventos para la selección de un juego en la lista
        private void LstGames_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LstGames.SelectedItem is SteamGame selectedGame)
            {
                OnGameSelected(selectedGame);
            }
        }

        // 2. Método para gestionar cuando se selecciona un juego en la interfaz
        private void OnGameSelected(SteamGame selectedGame)
        {
            _selectedGame = selectedGame;
            _activeLuaVariables.Clear();

            if (_selectedGame == null || string.IsNullOrEmpty(_selectedGame.InstallPath))
            {
                return;
            }

            // Escaneamos en busca de archivos .lua en la ruta de instalación del juego seleccionado
            var luaFiles = _luaConfigService.ScanForLuaFiles(_selectedGame.InstallPath);

            if (luaFiles.Count == 0)
            {
                return;
            }

            // Procesamos cada archivo encontrado y agregamos sus variables a la colección observable
            foreach (var file in luaFiles)
            {
                var variables = _luaConfigService.ParseLuaFile(file);
                foreach (var v in variables)
                {
                    _activeLuaVariables.Add(v);
                }
            }
        }

        // 3. Manejador de eventos para el botón de Nexus Mods
        private void BtnNexusMods_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://www.nexusmods.com",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo abrir el navegador: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 4. Manejador de eventos para el botón de Iniciar Juego
        private void BtnLaunchGame_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null || string.IsNullOrEmpty(_selectedGame.InstallPath))
            {
                MessageBox.Show("Por favor, selecciona un juego de la lista antes de intentar iniciarlo.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                MessageBox.Show("Preparando el lanzamiento para el juego seleccionado...", "Lanzador Asriel", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo iniciar el juego: {ex.Message}", "Error de Lanzamiento", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 5. Manejador de eventos para el botón de Actualizar / Refrescar
        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame != null)
            {
                OnGameSelected(_selectedGame);
                MessageBox.Show("Configuración Lua recargada correctamente.", "Actualizado", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("No hay ningún juego seleccionado para actualizar.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // 6. Manejador de eventos para cuando cambia el texto en el buscador de juegos (Soluciona el error actual)
        private void TxtGameSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is TextBox textBox)
            {
                string searchText = textBox.Text;
                // Aquí puedes implementar la lógica para filtrar tu lista de juegos de Steam según lo que escriba el usuario
            }
        }
    }
}
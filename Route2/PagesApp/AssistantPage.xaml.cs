using CommunityToolkit.Maui.Media;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Media;
using Route2.Models;
using Route2.Services;
using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Route2.PagesApp;

public partial class AssistantPage : ContentPage
{
    private readonly MapaService _mapaService;
    private VoiceNavigationTarget? _currentTarget;
    private bool _isListening;

    public AssistantPage()
    {
        InitializeComponent();
        _mapaService = new MapaService();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        SpeechToText.Default.RecognitionResultUpdated += OnRecognitionResultUpdated;
        SpeechToText.Default.RecognitionResultCompleted += OnRecognitionResultCompleted;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        SpeechToText.Default.RecognitionResultUpdated -= OnRecognitionResultUpdated;
        SpeechToText.Default.RecognitionResultCompleted -= OnRecognitionResultCompleted;
    }

    private void SetVisualState(int state, string customActionText = "")
    {
        switch (state)
        {
            case 0:
                AssistantTitle.Text = "Pronto";
                AssistantButton.Source = "assistant_button.png";
                AssistantActionText.Text = string.IsNullOrEmpty(customActionText) ? "Toque para Falar" : customActionText;
                break;

            case 1:
                AssistantTitle.Text = "Ouvindo";
                AssistantButton.Source = "assistant_button_listening.png";
                AssistantActionText.Text = string.IsNullOrEmpty(customActionText) ? "Fale o destino..." : customActionText;
                break;

            case 2:
                AssistantTitle.Text = "Processando";
                AssistantButton.Source = "assistant_button_make_route.png";
                AssistantActionText.Text = string.IsNullOrEmpty(customActionText) ? "Calculando Rota" : customActionText;
                break;

            case 3:
                AssistantTitle.Text = "Iniciando Navegação";
                AssistantButton.Source = "assistant_button_ready.png";
                AssistantActionText.Text = customActionText;
                break;
        }
    }

    private async void OnAssistantTapped(object sender, EventArgs e)
    {
        if (_isListening)
        {
            await SpeechToText.Default.StopListenAsync(CancellationToken.None);
            _isListening = false;
            SetVisualState(0);
            return;
        }

        bool isGranted = await SpeechToText.Default.RequestPermissions(CancellationToken.None);
        if (!isGranted)
        {
            SetVisualState(0, "Microfone não autorizado");
            await SpeakAsync("Permissão de microfone negada. Digite o destino no campo abaixo.");
            return;
        }

        try
        {
            _isListening = true;
            SetVisualState(1);

            var options = new SpeechToTextOptions
            {
                Culture = CultureInfo.GetCultureInfo("pt-BR"),
                ShouldReportPartialResults = true
            };

            await SpeechToText.Default.StartListenAsync(options, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _isListening = false;
            SetVisualState(0, "Erro no áudio. Use o campo abaixo");
            await DisplayAlert("Aviso de Voz", $"Não foi possível ativar o microfone neste dispositivo: {ex.Message}", "OK");
        }
    }

    private void OnRecognitionResultUpdated(object? sender, SpeechToTextRecognitionResultUpdatedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            AssistantActionText.Text = e.RecognitionResult;
        });
    }

    private void OnRecognitionResultCompleted(object? sender, SpeechToTextRecognitionResultCompletedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            _isListening = false;

            if (e.RecognitionResult.IsSuccessful && !string.IsNullOrWhiteSpace(e.RecognitionResult.Text))
            {
                await SearchAndPrepareNavigationAsync(e.RecognitionResult.Text);
            }
            else
            {
                SetVisualState(0, "Não entendi. Toque para falar");
                await SpeakAsync("Não consegui reconhecer a fala. Tente novamente.");
            }
        });
    }

    private async void OnManualSearchClicked(object sender, EventArgs e)
    {
        string query = ManualCommandEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(query))
            return;

        await SearchAndPrepareNavigationAsync(query);
    }

    private async Task SearchAndPrepareNavigationAsync(string query)
    {
        SetVisualState(2, $"Buscando: {query}");

        try
        {
            _currentTarget = await _mapaService.SearchDestinationBySpeechAsync(query);

            if (_currentTarget == null)
            {
                SimulationPanel.IsVisible = false;
                SetVisualState(0, $"Não encontrado: {query}");
                await SpeakAsync($"Não encontrei nenhum local cadastrado com o nome {query}.");
                return;
            }

            string floorText = _currentTarget.SubLocal.FloorLevel == 0
                ? "Térreo"
                : $"{_currentTarget.SubLocal.FloorLevel}º andar";

            FoundLocationLabel.Text = $"{_currentTarget.SubLocal.Name} ({_currentTarget.Local.Name} - {floorText})";
            BeaconInfoLabel.Text = $"Beacons vinculados no banco: {_currentTarget.Beacons.Count}";
            ProximityProgressBar.Progress = 0;
            TelemetryLabel.Text = "Pronto para simular deslocamento ou criar beacon.";
            SimulationPanel.IsVisible = true;

            SetVisualState(3, _currentTarget.SubLocal.Name);
            await SpeakAsync($"Destino localizado: {_currentTarget.SubLocal.Name}, no {floorText} de {_currentTarget.Local.Name}.");
        }
        catch (Exception ex)
        {
            SetVisualState(0, "Falha na consulta");
            await DisplayAlert("Erro", $"Erro ao consultar o banco de dados: {ex.Message}", "OK");
        }
    }

    private async void OnSimulateCreateBeaconClicked(object sender, EventArgs e)
    {
        if (_currentTarget == null)
            return;

        var random = new Random();
        string fakeMac = $"AA:BB:CC:{random.Next(10, 99)}:{random.Next(10, 99)}:{random.Next(10, 99)}";

        var simulatedBeacon = new BeaconItem
        {
            BeaconID = Guid.Empty,
            SubLocalID = _currentTarget.SubLocal.SubLocalID,
            Uuid = Guid.NewGuid().ToString(),
            MacAddress = fakeMac,
            CoordinateX = Math.Round(random.NextDouble() * 20, 2),
            CoordinateY = Math.Round(random.NextDouble() * 20, 2),
            IsActive = true
        };

        var result = await _mapaService.CreateBeaconAsync(simulatedBeacon);
        _currentTarget.Beacons.Add(simulatedBeacon);
        BeaconInfoLabel.Text = $"Beacons vinculados no banco: {_currentTarget.Beacons.Count}";

        if (result.IsSuccess)
        {
            TelemetryLabel.Text = $"Beacon {fakeMac} salvo no MySQL para {_currentTarget.SubLocal.Name}.";
            await SpeakAsync($"Beacon {fakeMac} cadastrado no banco de dados para {_currentTarget.SubLocal.Name}.");
        }
        else
        {
            TelemetryLabel.Text = $"Beacon {fakeMac} simulado em memória.";
            await SpeakAsync($"Beacon simulado localmente para {_currentTarget.SubLocal.Name}.");
        }
    }

    private async void OnSimulateNavigationClicked(object sender, EventArgs e)
    {
        if (_currentTarget == null)
            return;

        SimulateRouteButton.IsEnabled = false;
        SetVisualState(3, $"Indo para {_currentTarget.SubLocal.Name}");

        var activeBeacon = _currentTarget.Beacons.FirstOrDefault() ?? new BeaconItem
        {
            MacAddress = "SIM-BLE-01",
            SubLocalID = _currentTarget.SubLocal.SubLocalID
        };

        var steps = new[]
        {
            (Rssi: -85, Distance: "12 metros", Progress: 0.25, Instruction: $"Sinal do beacon {activeBeacon.MacAddress} detectado a 12 metros. Siga em frente."),
            (Rssi: -62, Distance: "4 metros", Progress: 0.65, Instruction: $"Aproximando-se de {_currentTarget.SubLocal.Name}. Sinal forte a 4 metros."),
            (Rssi: -43, Distance: "0,8 metros", Progress: 1.0, Instruction: $"Você chegou ao destino: {_currentTarget.SubLocal.Name}.")
        };

        foreach (var step in steps)
        {
            TelemetryLabel.Text = $"Beacon: {activeBeacon.MacAddress} | RSSI: {step.Rssi} dBm | Distância: {step.Distance}\n{step.Instruction}";
            ProximityProgressBar.Progress = step.Progress;
            await SpeakAsync(step.Instruction);
            await Task.Delay(1000);
        }

        SimulateRouteButton.IsEnabled = true;
    }

    private static async Task SpeakAsync(string message)
    {
        var locales = await TextToSpeech.Default.GetLocalesAsync();
        var ptLocale = locales.FirstOrDefault(l => l.Language.StartsWith("pt", StringComparison.OrdinalIgnoreCase));

        var options = new SpeechOptions
        {
            Volume = 1.0f,
            Pitch = 1.0f,
            Locale = ptLocale
        };

        await TextToSpeech.Default.SpeakAsync(message, options);
    }

    private async void OnSavedPlacesTapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(SavedPlacesPage));
    }

    private async void OnSettingsTapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(SettingsPage));
    }
}
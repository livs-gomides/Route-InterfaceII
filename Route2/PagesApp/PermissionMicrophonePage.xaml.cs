
using Microsoft.Maui.ApplicationModel;

namespace Route2;

public partial class PermissionMicrophonePage : ContentPage
{
    public PermissionMicrophonePage()
    {
        InitializeComponent();
    }

    private async void OnAllowClicked(object sender, EventArgs e)
    {
        try
        {
            var status = await Permissions.CheckStatusAsync<
                Permissions.Microphone>();

            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<
                    Permissions.Microphone>();
            }

            if (status == PermissionStatus.Granted)
            {
                await Shell.Current.GoToAsync(
                    nameof(PermissionBluetoothPage));
            }
            else
            {
                await DisplayAlert(
                    "Permissão Necessária",
                    "Para utilizar os comandos de voz do route, permita o acesso ao microfone nas configurações do dispositivo.",
                    "Ok");
            }
        }
        catch (FeatureNotSupportedException)
        {
            await DisplayAlert(
                "Recurso Indisponível",
                "O acesso ao microfone não é suportado nesta plataforma.",
                "Ok");
        }
        catch (PermissionException)
        {
            await DisplayAlert(
                "Erro de Permissão",
                "Não foi possível solicitar o acesso ao microfone.",
                "Ok");
        }
        catch (Exception)
        {
            await DisplayAlert(
                "Erro",
                "Ocorreu um problema ao solicitar o microfone.",
                "Ok");
        }
    }

    private async void OnDenyClicked(object sender, EventArgs e)
    {

    }
}

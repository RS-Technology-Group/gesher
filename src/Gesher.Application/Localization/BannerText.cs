using System.Globalization;

namespace Gesher.Application.Localization;

/// <summary>Texts the service writes in desktop notifications. Default is English.</summary>
public static class BannerText
{
    private static volatile bool _portuguese;

    public static void UseCulture(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        _portuguese = string.Equals(culture.TwoLetterISOLanguageName, "pt", StringComparison.OrdinalIgnoreCase);
    }

    public static string Open => Pick("Open", "Abrir");
    public static string Connected => Pick("iPhone connected", "iPhone conectado");
    public static string Disconnected => Pick("iPhone disconnected", "iPhone desconectado");
    public static string ConnectionReady => Pick("Your phone is connected to Gesher.", "Seu telefone está conectado ao Gesher.");
    public static string ConnectionLost => Pick("Connection to your phone was lost.", "A conexão com seu telefone foi perdida.");
    public static string NewMessage => Pick("New message", "Nova mensagem");
    public static string UnknownSender => Pick("Unknown", "Desconhecido");
    public static string UnknownCaller => Pick("Unknown caller", "Chamador desconhecido");
    public static string Phone => Pick("Phone", "Telefone");
    public static string IncomingCall => Pick("Incoming call", "Recebendo chamada");
    public static string OnCall => Pick("On call", "Em chamada");
    public static string MissedCall => Pick("Missed call", "Chamada perdida");
    public static string CallEnded => Pick("Call ended", "Chamada encerrada");
    public static string Answer => Pick("Answer", "Atender");
    public static string Decline => Pick("Decline", "Recusar");
    public static string HangUp => Pick("Hang up", "Desligar");

    public static string NewNotifications(int count) => count == 1
        ? Pick("New notification", "Nova notificação")
        : Pick($"{count} new notifications", $"{count} novas notificações");

    public static string WithNewCount(string title, int count) =>
        Pick($"{title} ({count} new)", $"{title} ({count} novas)");

    private static string Pick(string english, string portuguese) => _portuguese ? portuguese : english;
}

namespace PhoneBrowser.Desktop.Errors;

public static partial class ErrorMessages
{
    public static UserMessage UsbConnection(UsbConnectionError error) => error switch
    {
        UsbConnectionError.NotDetected => new(
            "Nie widzimy telefonu",
            "Sprawdź, czy kabel jest dobrze podłączony do telefonu i komputera. Na telefonie wybierz „Przesyłanie plików”, a nie samo ładowanie."),

        UsbConnectionError.NoAccess => new(
            "Telefon nie udostępnia zdjęć",
            "Odblokuj ekran telefonu. Jeśli telefon pyta o zgodę na dostęp do danych, wybierz „Zezwól”."),

        UsbConnectionError.Unknown => new(
            "Coś poszło nie tak",
            "Odłącz kabel, podłącz go ponownie i spróbuj jeszcze raz."),

        _ => throw new ArgumentOutOfRangeException(nameof(error), error, null)
    };
}
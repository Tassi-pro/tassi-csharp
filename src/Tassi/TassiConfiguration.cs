namespace Tassi;

/// <summary>
/// Configuration principale pour l'API Tassi
/// </summary>
public static class TassiConfiguration
{
    public const string VERSION = "1.0.0";

    private static string? _apiKey;
    private static string? _apiBase;
    private static string _environment = "sandbox";
    private static bool _verifySslCerts = true;

    public static string? ApiKey
    {
        get => _apiKey;
        set => _apiKey = value;
    }

    public static string? ApiBase
    {
        get => _apiBase;
        set => _apiBase = value;
    }

    public static string Environment
    {
        get => _environment;
        set
        {
            if (value != "sandbox" && value != "live")
                throw new ArgumentException("Environment must be 'sandbox' or 'live'");
            _environment = value;
        }
    }

    public static bool VerifySslCerts
    {
        get => _verifySslCerts;
        set => _verifySslCerts = value;
    }

    public static void SetApiKey(string apiKey)
    {
        _apiKey = apiKey;
    }

    public static void SetEnvironment(string environment)
    {
        Environment = environment;
    }

    public static void SetApiBase(string apiBase)
    {
        _apiBase = apiBase;
    }

    public static void SetVerifySslCerts(bool verify)
    {
        _verifySslCerts = verify;
    }
}
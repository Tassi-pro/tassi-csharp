# Guide de démarrage rapide - Tassi C# SDK

Ce guide vous accompagne pas à pas pour installer et utiliser le SDK Tassi.

## Étape 1 : Installer .NET

### Windows

Téléchargez et installez depuis [dotnet.microsoft.com](https://dotnet.microsoft.com/download)

### Linux (Ubuntu/Debian)

```bash
sudo apt update
sudo apt install -y dotnet-sdk-6.0
```

### macOS

```bash
brew install dotnet
```

### Vérifier l'installation

```bash
dotnet --version
```

## Étape 2 : Créer votre projet

```bash
# Créer un nouveau projet console
mkdir MonProjetTassi
cd MonProjetTassi
dotnet new console
```

## Étape 3 : Installer Tassi

### Option A : Via NuGet (quand publié)

```bash
dotnet add package Tassi
```

### Option B : Via référence locale

```bash
# Cloner le SDK
git clone https://github.com/Tassi-pro/tassi-csharp.git

# Ajouter la référence
dotnet add reference ../tassi-csharp/src/Tassi/Tassi.csproj
```

### Option C : Copier les sources

Copiez le dossier `src/Tassi` dans votre solution et ajoutez la référence.

## Étape 4 : Vérifier l'installation

Modifiez `Program.cs` :

```csharp
using Tassi;

Console.WriteLine($"Tassi SDK version: {TassiConfiguration.VERSION}");
```

Exécutez :

```bash
dotnet run
```

**Sortie attendue :**
```
Tassi SDK version: 1.0.0
```

## Étape 5 : Premier script

Modifiez `Program.cs` :

```csharp
using Tassi;

// Configuration
TassiConfiguration.SetApiKey("votre_cle_api_ici");
TassiConfiguration.SetEnvironment("sandbox");

// Test de connexion
try
{
    var result = await Package.AllAsync();
    var packages = result["packages"] as Newtonsoft.Json.Linq.JArray;

    Console.WriteLine("Connexion réussie à l'API Tassi!");
    Console.WriteLine($"SDK Version: {TassiConfiguration.VERSION}");
    Console.WriteLine($"Environnement: {TassiConfiguration.Environment}");
    Console.WriteLine($"Nombre de packages: {packages?.Count ?? 0}");
}
catch (Exception ex)
{
    Console.WriteLine($"Erreur de connexion: {ex.Message}");
}
```

## Étape 6 : Configurer vos credentials

### Option A : Directement dans le code (pour tester)

```csharp
TassiConfiguration.SetApiKey("sk_test_votre_cle_ici");
```

### Option B : Variables d'environnement (recommandé)

**1. Créer un fichier `appsettings.json` :**

```json
{
  "Tassi": {
    "ApiKey": "sk_test_votre_cle_ici",
    "Environment": "sandbox"
  }
}
```

**2. Installer le package de configuration :**

```bash
dotnet add package Microsoft.Extensions.Configuration.Json
```

**3. Utiliser dans votre code :**

```csharp
using Microsoft.Extensions.Configuration;
using Tassi;

var config = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json")
    .Build();

TassiConfiguration.SetApiKey(config["Tassi:ApiKey"]!);
TassiConfiguration.SetEnvironment(config["Tassi:Environment"]!);
```

**4. Ajouter au `.gitignore` :**

```
appsettings.json
```

## Exemples d'utilisation

### Exemple 1 : Lister les packages

```csharp
using Tassi;
using Newtonsoft.Json.Linq;

TassiConfiguration.SetApiKey("votre_cle");

var result = await Package.AllAsync();
var packages = result["packages"] as JArray;

foreach (var pkg in packages!)
{
    Console.WriteLine($"Package {pkg["id"]}:");
    Console.WriteLine($"  - Tracking: {pkg["tracking_number"]}");
    Console.WriteLine($"  - Status: {pkg["status"]}");
    Console.WriteLine($"  - Description: {pkg["description"]}");
    Console.WriteLine();
}
```

### Exemple 2 : Créer et confirmer une expédition

```csharp
using Tassi;
using Newtonsoft.Json.Linq;

TassiConfiguration.SetApiKey("votre_cle");

var shipmentData = new Dictionary<string, object>
{
    { "marketplace_id", "1" },
    { "customer", new Dictionary<string, object>
        {
            { "first_name", "John" },
            { "last_name", "Doe" },
            { "email", "john@example.com" },
            { "address", "123 Main St" },
            { "city", "Cotonou" },
            { "country_code", "BJ" }
        }
    },
    { "pickup_point_id", 4 },
    { "package", new Dictionary<string, object>
        {
            { "description", "Test package" },
            { "weight", 2.5 },
            { "dimensions", "20x15x10" },
            { "declared_value", "50" },
            { "currency", "XOF" }
        }
    }
};

try
{
    // Étape 1: Créer l'expédition
    var result = await Shipment.CreateAsync(shipmentData);
    var options = result["delivery_options"] as JArray;

    Console.WriteLine("Options de livraison disponibles:");
    foreach (var option in options!)
    {
        Console.WriteLine($"  - {option["option_type"]}: {option["cost"]} (route {option["route"]!["id"]})");
    }

    // Étape 2: Confirmer avec la première option
    var routeId = options[0]["route"]!["id"]!.ToObject<int>();
    var confirmation = await Shipment.ConfirmAsync(routeId);

    Console.WriteLine("\nExpédition confirmée!");
    Console.WriteLine($"Message: {confirmation.GetValue<string>("message")}");
    Console.WriteLine($"Montant débité: {confirmation["movement"]!["amount"]}");
}
catch (Exception ex)
{
    Console.WriteLine($"Erreur: {ex.Message}");
}
```

### Exemple 3 : Gérer une marketplace

```csharp
using Tassi;
using Newtonsoft.Json.Linq;

TassiConfiguration.SetApiKey("votre_cle");

// Récupérer une marketplace
var marketplace = await Marketplace.RetrieveAsync(1);
Console.WriteLine($"Marketplace: {marketplace.GetValue<string>("name")}");
Console.WriteLine($"Active: {marketplace.GetValue<bool>("is_active")}");

// Historique du wallet
var mp = new Marketplace(1);
var history = await mp.GetWalletHistoryAsync();
var movements = history["wallet_movements"] as JArray;

Console.WriteLine($"Mouvements: {movements!.Count}");
foreach (var movement in movements)
{
    Console.WriteLine($"  - {movement["action"]}: {movement["amount"]}");
}
```

## Structure recommandée du projet

```
MonProjetTassi/
├── MonProjetTassi.csproj
├── Program.cs
├── appsettings.json          # Configuration (ne pas committer)
├── appsettings.example.json  # Exemple de configuration
└── .gitignore
```

### MonProjetTassi.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net6.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Tassi" Version="1.0.0" />
    <PackageReference Include="Microsoft.Extensions.Configuration.Json" Version="7.0.0" />
  </ItemGroup>

</Project>
```

### .gitignore

```
bin/
obj/
appsettings.json
*.user
.vs/
```

### appsettings.example.json

```json
{
  "Tassi": {
    "ApiKey": "votre_cle_api_ici",
    "Environment": "sandbox"
  }
}
```

## Gestion des erreurs

```csharp
using Tassi;
using Tassi.Exceptions;

TassiConfiguration.SetApiKey("votre_cle");

// Test récupération package inexistant
try
{
    var pkg = await Package.RetrieveAsync(999999);
}
catch (NotFoundException)
{
    Console.WriteLine("Package non trouvé");
}
catch (ApiConnectionException ex)
{
    Console.WriteLine($"Erreur de connexion: HTTP {ex.HttpStatus}");
}
catch (InvalidRequestException ex)
{
    Console.WriteLine($"Paramètres invalides: {ex.Message}");
}
catch (TassiException ex)
{
    Console.WriteLine($"Erreur Tassi: {ex.Message}");
}

// Test confirmation route invalide
try
{
    var result = await Shipment.ConfirmAsync(999999);
}
catch (ApiConnectionException ex)
{
    Console.WriteLine($"Erreur confirmation ({ex.HttpStatus}): {ex.Message}");
}
```

## Récapitulatif des méthodes

| Ressource | Méthode | Description |
|-----------|---------|-------------|
| **Package** | `AllAsync(params?)` | Lister les packages |
| | `RetrieveAsync(id)` | Récupérer un package |
| | `UpdateAsync(id, params)` | Mettre à jour un package |
| **Shipment** | `CreateAsync(params)` | Créer, obtenir options |
| | `ConfirmAsync(routeId)` | Confirmer l'expédition |
| **Marketplace** | `RetrieveAsync(id)` | Récupérer une marketplace |
| | `UpdateAsync(id, params)` | Mettre à jour |
| | `GetWalletHistoryAsync()` | Historique wallet |

## Commandes utiles

```bash
# Créer un nouveau projet
dotnet new console -n MonProjet

# Ajouter un package
dotnet add package Tassi

# Compiler
dotnet build

# Exécuter
dotnet run

# Lancer les tests
dotnet test

# Publier
dotnet publish -c Release
```

## Prochaines étapes

1. **Lire la documentation complète** : [README.md](README.md)
2. **Explorer les tests** : Voir les fichiers dans `tests/`
3. **Rejoindre la communauté** : [GitHub Issues](https://github.com/Tassi-pro/tassi-csharp/issues)

## Besoin d'aide ?

- **Documentation** : [README.md](README.md)
- **Issues** : [GitHub Issues](https://github.com/Tassi-pro/tassi-csharp/issues)

---

Vous êtes maintenant prêt à utiliser le SDK Tassi C# ! 🚀
# Tassi C# SDK

SDK C# officiel pour l'API Tassi - Solution complète de logistique et d'expédition.

> **Nouveau ?** Consultez le [Guide de démarrage rapide](QUICKSTART.md) pour une installation pas à pas.

## Table des matières

- [Installation](#installation)
- [Configuration](#configuration)
- [Utilisation](#utilisation)
- [Ressources disponibles](#ressources-disponibles)
- [Gestion des erreurs](#gestion-des-erreurs)
- [Tests](#tests)
- [Support](#support-et-contribution)

## Installation

### Prérequis

- .NET 6.0 ou supérieur
- Visual Studio 2022 / VS Code / Rider

### Via NuGet (quand publié)

```bash
dotnet add package Tassi
```

### Via GitHub

```bash
# Cloner le repository
git clone https://github.com/Tassi-pro/tassi-csharp.git

# Ajouter la référence au projet
dotnet add reference path/to/Tassi.csproj
```

### Vérification

```csharp
using Tassi;

Console.WriteLine($"Version: {TassiConfiguration.VERSION}");
```

## Configuration

```csharp
using Tassi;

// Configuration de base
TassiConfiguration.SetApiKey("votre_cle_api");
TassiConfiguration.SetEnvironment("sandbox"); // ou "live"
```

### Configuration avancée

```csharp
// Désactiver la vérification SSL (développement uniquement)
TassiConfiguration.SetVerifySslCerts(false);

// URL de base personnalisée
TassiConfiguration.SetApiBase("https://custom-api.example.com");
```

## Utilisation

### Créer et confirmer une expédition

```csharp
using Tassi;

TassiConfiguration.SetApiKey("votre_cle_api");

var shipmentData = new Dictionary<string, object>
{
    { "marketplace_id", "1" },
    { "customer", new Dictionary<string, object>
        {
            { "first_name", "John" },
            { "last_name", "Doe" },
            { "email", "john.doe@example.com" },
            { "address", "123 Main Street" },
            { "city", "Cotonou" },
            { "country_code", "BJ" }
        }
    },
    { "pickup_point_id", 4 },
    { "package", new Dictionary<string, object>
        {
            { "description", "Colis test" },
            { "weight", 5 },
            { "dimensions", "10x10x10" },
            { "declared_value", "100" },
            { "currency", "USD" },
            { "insurance", false }
        }
    }
};

try
{
    // Étape 1: Créer l'expédition et obtenir les options
    var result = await Shipment.CreateAsync(shipmentData);

    Console.WriteLine("Options de livraison:");
    var options = result["delivery_options"] as JArray;
    foreach (var option in options!)
    {
        Console.WriteLine($"- {option["option_type"]}: {option["cost"]}");
        Console.WriteLine($"  Route ID: {option["route"]!["id"]}");
    }

    // Étape 2: Confirmer avec l'option choisie
    var routeId = options[0]["route"]!["id"]!.ToObject<int>();
    var confirmation = await Shipment.ConfirmAsync(routeId);

    Console.WriteLine($"Message: {confirmation.GetValue<string>("message")}");
    Console.WriteLine($"Montant débité: {confirmation["movement"]!["amount"]}");
}
catch (Exception ex)
{
    Console.WriteLine($"Erreur: {ex.Message}");
}
```

### Gérer les packages

```csharp
using Tassi;

// Lister tous les packages
var result = await Package.AllAsync();
var packages = result["packages"] as JArray;

Console.WriteLine($"Nombre de packages: {packages!.Count}");
foreach (var pkg in packages)
{
    Console.WriteLine($"- {pkg["tracking_number"]}: {pkg["status"]}");
}

// Récupérer un package spécifique
var package = await Package.RetrieveAsync(4);
Console.WriteLine($"Package: {package.GetValue<string>("tracking_number")}");
Console.WriteLine($"Status: {package.GetValue<string>("status")}");

// Mettre à jour un package
var updated = await Package.UpdateAsync(4, new Dictionary<string, object>
{
    { "description", "Nouvelle description" },
    { "weight", "15.0" }
});
```

### Gérer les marketplaces

```csharp
using Tassi;

// Récupérer une marketplace
var marketplace = await Marketplace.RetrieveAsync(1);
Console.WriteLine($"Marketplace: {marketplace.GetValue<string>("name")}");
Console.WriteLine($"Active: {marketplace.GetValue<bool>("is_active")}");

// Mettre à jour
var updated = await Marketplace.UpdateAsync(1, new Dictionary<string, object>
{
    { "website", "nouveau-site.com" }
});

// Historique du wallet
var mp = new Marketplace(1);
var history = await mp.GetWalletHistoryAsync();
var movements = history["wallet_movements"] as JArray;

Console.WriteLine($"Mouvements: {movements!.Count}");
foreach (var movement in movements)
{
    Console.WriteLine($"{movement["action"]}: {movement["amount"]}");
}
```

## Ressources disponibles

### Package

| Méthode | Description |
|---------|-------------|
| `Package.AllAsync(params?)` | Liste tous les packages |
| `Package.RetrieveAsync(id)` | Récupère un package par ID |
| `Package.UpdateAsync(id, params)` | Met à jour un package |

### Shipment

| Méthode | Description |
|---------|-------------|
| `Shipment.CreateAsync(params)` | Crée une expédition, retourne les options |
| `Shipment.ConfirmAsync(routeId)` | Confirme l'expédition avec la route choisie |

### Marketplace

| Méthode | Description |
|---------|-------------|
| `Marketplace.RetrieveAsync(id)` | Récupère une marketplace |
| `Marketplace.UpdateAsync(id, params)` | Met à jour une marketplace |
| `marketplace.GetWalletHistoryAsync()` | Historique du portefeuille |

## Gestion des erreurs

```csharp
using Tassi;
using Tassi.Exceptions;

try
{
    var package = await Package.RetrieveAsync("invalid_id");
}
catch (InvalidRequestException ex)
{
    Console.WriteLine($"Paramètres invalides: {ex.Message}");
}
catch (NotFoundException ex)
{
    Console.WriteLine($"Package non trouvé: {ex.Message}");
}
catch (ApiConnectionException ex)
{
    Console.WriteLine($"Erreur API ({ex.HttpStatus}): {ex.Message}");
}
catch (AuthenticationException ex)
{
    Console.WriteLine($"Erreur d'authentification: {ex.Message}");
}
catch (TassiException ex)
{
    Console.WriteLine($"Erreur Tassi: {ex.Message}");
}
```

### Hiérarchie des exceptions

```
TassiException (base)
├── InvalidRequestException     # Paramètres invalides
├── ApiConnectionException      # Erreur HTTP
├── AuthenticationException     # Authentification échouée
├── NotFoundException          # Ressource non trouvée (404)
└── ValidationException        # Validation des données échouée
```

## Tests

```bash
# Lancer tous les tests unitaires
dotnet test

# Tests avec couverture
dotnet test --collect:"XPlat Code Coverage"
```

## Structure du projet

```
tassi-csharp/
├── src/
│   └── Tassi/
│       ├── Tassi.csproj
│       ├── TassiConfiguration.cs
│       ├── TassiObject.cs
│       ├── TassiResponse.cs
│       ├── Resource.cs
│       ├── Requestor.cs
│       ├── Util.cs
│       ├── Package.cs
│       ├── Shipment.cs
│       ├── Marketplace.cs
│       └── Exceptions/
│           ├── TassiException.cs
│           ├── InvalidRequestException.cs
│           ├── ApiConnectionException.cs
│           ├── AuthenticationException.cs
│           ├── NotFoundException.cs
│           └── ValidationException.cs
├── tests/
│   └── Tassi.Tests/
│       ├── Tassi.Tests.csproj
│       ├── PackageTests.cs
│       ├── ShipmentTests.cs
│       └── MarketplaceTests.cs
├── Tassi.sln
├── README.md
└── QUICKSTART.md
```

## Support et contribution

### Signaler un bug

Ouvrez une issue sur [GitHub Issues](https://github.com/Tassi-pro/tassi-csharp/issues)

### Contribution

1. Fork le projet
2. Créer une branche feature (`git checkout -b feature/nouvelle-fonctionnalite`)
3. Commit vos changements (`git commit -am 'Ajouter nouvelle fonctionnalité'`)
4. Push vers la branche (`git push origin feature/nouvelle-fonctionnalite`)
5. Créer une Pull Request

## Informations supplémentaires

- **Version** : 1.0.0
- **.NET** : >= 6.0
- **URL de l'API** : https://api.tassi.pro - Live
- **URL de l'API** : https://sandbox-api.tassi.pro - Sandbox
- **Environnements** : sandbox, live

---

**Tassi C# SDK** - Simplifiez vos intégrations logistiques

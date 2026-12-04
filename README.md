# POC — Projet d'étude

## Accès local (développement)

| Service | URL / adresse |
|---|---|
| IHM Angular (`ng serve`, port par défaut) | [http://localhost:4200](http://localhost:4200) |
| Gateway YARP | [http://localhost:5122](http://localhost:5122) |
| API .NET | [http://localhost:5145](http://localhost:5145) |
| Swagger UI | [http://localhost:5145/swagger](http://localhost:5145/swagger) |
| Document OpenAPI | [http://localhost:5145/openapi/v1.json](http://localhost:5145/openapi/v1.json) |
| PostgreSQL | `localhost:5433` |
| MongoDB | `localhost:27017` |

La gateway écoute aussi sur `https://localhost:7209` et l'API sur `https://localhost:7240`. Ces adresses sont disponibles lorsque les services correspondants sont démarrés.

## Technologies

| Composant | Technologie |
|---|---|
| IHM | Angular |
| Gateway | YARP |
| API | .NET / C# |
| Bases de données | PostgreSQL et MongoDB |
| Environnement | Docker Compose sur un serveur physique unique |

## Réalisation

### Arborescence du projet

```text
poc/
├── docker-compose.yml
├── api/        # API .NET
├── gateway/    # Gateway YARP
└── web/        # IHM Angular
```

### Démarrage des bases de données

Le fichier `docker-compose.yml` définit les services PostgreSQL et MongoDB :

```yaml
services:
  postgres:
    image: postgres:16
    container_name: poc-postgres
    environment:
      POSTGRES_USER: poc
      POSTGRES_PASSWORD: poc
      POSTGRES_DB: pocdb
    ports:
      - "5433:5432"
    volumes:
      - pgdata:/var/lib/postgresql/data

  mongo:
    image: mongo:7
    container_name: poc-mongo
    environment:
      MONGO_INITDB_ROOT_USERNAME: poc
      MONGO_INITDB_ROOT_PASSWORD: poc
    ports:
      - "27017:27017"
    volumes:
      - mongodata:/data/db

volumes:
  pgdata:
  mongodata:
```

> Les identifiants ci-dessus sont des exemples destinés au développement local. Ils ne doivent pas être utilisés en production.
>
> PostgreSQL est publié sur le port `5433` de la machine et écoute sur `5432` dans le conteneur. En cas de conflit ou d'erreur de connexion, voir [PG-PORT-01](#pg-port-01).

Lancer les services depuis le dossier contenant `docker-compose.yml` :

```sh
docker compose up -d
docker compose ps
```

### Vérification des connexions

Vérifier la connexion à PostgreSQL :

```sh
docker exec -it poc-postgres psql -U poc -d pocdb -c "select 1;"
```
Résultat attendu : ?column? | 1 (1 row)

Vérifier la connexion à MongoDB :

```sh
docker exec -it poc-mongo mongosh -u poc -p poc --authenticationDatabase admin --eval "db.runCommand({ping:1})"
```
Résultat attendu : { ok: 1 }


### API
Creation de l'API .NET C#
``` sh
cd api
dotnet new webapi -n Poc.Api --use-controllers -o . 
```
Packages NuGet
```sh
dotnet add package Microsoft.EntityFrameworkCore --version 10.*
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL --version 10.*
dotnet add package Microsoft.EntityFrameworkCore.Design --version 10.*
dotnet tool install --global dotnet-ef
```
Modèle (Models/Product.cs)
```c#
namespace Poc.Api.Models;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
```
DbContext (Data/AppDbContext.cs)
```c#
using Microsoft.EntityFrameworkCore;
using Poc.Api.Models;

namespace Poc.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(e =>
        {
            e.Property(p => p.Name).IsRequired().HasMaxLength(200);
            e.Property(p => p.Price).HasPrecision(10, 2);
        });
    }
}
```
Chaîne de connexion (appsettings.json)
```json
"ConnectionStrings": {
  "Postgres": "Host=localhost;Port=5433;Database=pocdb;Username=poc;Password=poc"
}
```
Pour le conflit de port ou une erreur d'authentification PostgreSQL, voir [PG-PORT-01](#pg-port-01).

Enregistrement (Program.cs)
```c#
using Microsoft.EntityFrameworkCore;
using Poc.Api.Data;

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));
```
Dans le meme fichier apres app = 
```c#
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}
```
Migration initiale
```sh
dotnet ef migrations add InitialCreate
```

### Swagger / OpenAPI

L'API utilise OpenAPI pour générer la description JSON et Swagger UI pour explorer et tester les endpoints. Depuis le dossier `api`, ajouter les packages utilisés par le projet :

```sh
dotnet add package Microsoft.AspNetCore.OpenApi --version 10.0.14
dotnet add package Swashbuckle.AspNetCore.SwaggerUI --version 11.0.1
```

Dans `Program.cs`, enregistrer OpenAPI puis exposer le document et l'interface uniquement en environnement de développement :

```c#
builder.Services.AddOpenApi();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Poc API v1");
    });
}
```

Lancer l'API avec `dotnet run` depuis `api`. Le profil de lancement active `Development` et ouvre Swagger UI à `http://localhost:5145/swagger` (ou `https://localhost:7240/swagger`). Le document OpenAPI est accessible sur `/openapi/v1.json`.

### Gateway YARP

La gateway YARP relaie les routes `/api`, `/swagger` et `/openapi` vers l'API, configurée sur `http://localhost:5145`. Depuis le dossier `gateway`, le package utilisé est :

```sh
dotnet add package Yarp.ReverseProxy --version 2.3.0
```

Le proxy est chargé depuis la section `ReverseProxy` de `appsettings.json` :

```c#
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

app.UseCors();
app.MapReverseProxy();
app.Run();
```

La politique CORS autorise l'IHM Angular sur `http://localhost:4200`.

Contrôleur (Controllers/ProductsController.cs)
```c#
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Poc.Api.Data;
using Poc.Api.Models;

namespace Poc.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _db;
    public ProductsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<Product>>> GetAll() =>
        await _db.Products.AsNoTracking().OrderBy(p => p.Id).ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Product>> GetById(int id)
    {
        var product = await _db.Products.FindAsync(id);
        return product is null ? NotFound() : product;
    }

    [HttpPost]
    public async Task<ActionResult<Product>> Create(Product product)
    {
        product.Id = 0;
        product.CreatedAt = DateTime.UtcNow;
        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Product input)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();

        product.Name = input.Name;
        product.Description = input.Description;
        product.Price = input.Price;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
```
### Lancement et test de l'API via la gateway

Démarrer les deux applications dans des terminaux séparés, depuis la racine du dépôt :

```sh
# Terminal 1
cd api
dotnet run --launch-profile http
```

```sh
# Terminal 2
cd gateway
dotnet run --launch-profile http
```

Tester les endpoints en passant par la gateway (`localhost:5122`) :

```sh
curl http://localhost:5122/api/products
curl http://localhost:5122/api/audit
```

Les mêmes endpoints peuvent être appelés directement sur l'API (`localhost:5145`) :

```sh
curl http://localhost:5145/api/products
curl http://localhost:5145/api/audit
```

Le port `localhost:5000` correspond au lancement de l'API sans profil (`dotnet run --no-launch-profile`), et non au profil `http` utilisé ci-dessus. Pour ce mode, les tests directs sont :

```sh
curl http://localhost:5000/api/products
curl http://localhost:5000/api/audit
```

### Interface Web Angular

Le projet Angular se trouve dans `web`. Après avoir démarré Docker, l'API et la gateway comme décrit plus haut, installer les dépendances et lancer le serveur de développement :

```sh
cd web
npm ci
npm start
```

Ouvrir ensuite [http://localhost:4200](http://localhost:4200). L'URL de l'API est définie dans `src/environnement/environnement.ts` et pointe vers `http://localhost:5122/api`; le navigateur passe donc par la gateway. La gateway autorise l'origine Angular `http://localhost:4200` via CORS.

L'interface permet de consulter la liste des produits, d'en créer et d'en supprimer, puis de consulter les journaux d'audit. Les appels HTTP sont centralisés dans `src/app/api.service.ts`.

### Journalisation

L'API utilise MongoDB pour conserver les journaux d'audit. Depuis le dossier `api`, installer le pilote utilisé par le projet :

```sh
dotnet add package MongoDB.Driver --version 3.14.1
```

La connexion et la base sont configurées dans `appsettings.json` :

```json
{
  "ConnectionStrings": {
    "Mongo": "mongodb://poc:poc@localhost:27017"
  },
  "Mongo": {
    "Database": "pocaudit"
  }
}
```

`Program.cs` enregistre `IAuditService` avec `AuditService`. Les opérations `POST`, `PUT` et `DELETE` sur `/api/products` ajoutent un document dans la collection `auditLogs`. Chaque document contient l'action, le type et l'identifiant de l'entité, la date et l'instantané (`Snapshot`) au format BSON. L'instantané est converti en utilisant le type réel de l'entité avant son enregistrement.

Consulter tous les événements ou filtrer par identifiant de produit :

```http
GET /api/audit
GET /api/audit?entityId=1
```

Exemple :

```sh
curl http://localhost:5145/api/audit
```

MongoDB doit être démarré pour que les opérations d'audit fonctionnent :

```sh
docker compose up -d mongo
docker exec poc-mongo mongosh -u poc -p poc --authenticationDatabase admin --eval "db.runCommand({ping:1})"
```




### Troubleshooting

#### PG-PORT-01

**Contexte :** si un PostgreSQL est déjà installé sur la machine, il peut occuper le port `5432`. L'API peut alors joindre cette instance au lieu du conteneur et échouer avec une erreur de connexion ou d'authentification.

**Solution :** publier le port du conteneur `5432` sur le port hôte `5433` dans `docker-compose.yaml`, puis utiliser `Host=localhost;Port=5433` dans la chaîne de connexion de l'API. Appliquer le changement avec `docker compose up -d postgres`.

Si l'erreur `28P01` persiste avec un volume PostgreSQL déjà initialisé, les variables `POSTGRES_*` de Compose ne changent pas le mot de passe existant. En développement, aligner le rôle avec la configuration de l'API sans supprimer les données :

```sh
docker exec -it poc-postgres psql -U poc -d pocdb -c "ALTER ROLE poc WITH PASSWORD 'poc';"
```
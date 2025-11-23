using System.Text.Json;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using CartService.models;

namespace CartService.Services
{
    public class RedisCartService
    {
        private readonly IDatabase _db;
        private readonly ILogger<RedisCartService> _logger;
        private readonly TimeSpan _cartExpiry = TimeSpan.FromDays(7);

        public RedisCartService(IConnectionMultiplexer redis, ILogger<RedisCartService> logger)
        {
            //obtient l'interface pour faire des opérations sur la base Redis.
            _db = redis.GetDatabase();
            _logger = logger;
        }

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            //Elle indique que les noms des propriétés des objets C# doivent être écrits en camelCase dans le JSON.
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        // GET
        public async Task<CartViewModel?> GetCartAsync(string clientId)
        {
            //récupère la chaîne JSON depuis Redis.
            var json = await _db.StringGetAsync(clientId);
            if (json.IsNullOrEmpty) return null;

            try
            {
                var cart = JsonSerializer.Deserialize<CartViewModel>(json!, JsonOptions)!;
                _logger.LogInformation("Panier chargé pour {ClientId} ({ItemCount} articles)", clientId, cart.Items.Count);
                return cart;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur désérialisation panier {ClientId}", clientId);
                return null;
            }
        }

        // SAVE (avec TTL + timestamp)
        private async Task SaveCartAsync(string clientId, CartViewModel cart)
        {
            cart.LastUpdated = DateTime.UtcNow;
            var json = JsonSerializer.Serialize(cart, JsonOptions);
            await _db.StringSetAsync(clientId, json, _cartExpiry);
            _logger.LogDebug("Panier sauvegardé pour {ClientId}", clientId);
        }

        // ADD ITEM
        public async Task<CartViewModel> AddOrUpdateItemAsync(string clientId, CartItem newItem)
        {
            if (newItem.Quantite <= 0) throw new ArgumentException("Quantité doit être > 0");

            var cart = await GetCartAsync(clientId) ?? new CartViewModel();

            var existing = cart.Items.FirstOrDefault(i => i.ProduitId == newItem.ProduitId);
            if (existing != null)
            {
                existing.Quantite += newItem.Quantite;
                _logger.LogInformation("Quantité augmentée pour produit {ProduitId}", newItem.ProduitId);
            }
            else
            {
                cart.Items.Add(newItem);
                _logger.LogInformation("Nouvel article ajouté : {Nom}", newItem.Nom);
            }

            await SaveCartAsync(clientId, cart);
            return cart;
        }

        // UPDATE QUANTITY
        public async Task<CartViewModel?> UpdateQuantityAsync(string clientId, int produitId, int quantite)
        {
            var cart = await GetCartAsync(clientId);
            if (cart == null) return null;

            var item = cart.Items.FirstOrDefault(i => i.ProduitId == produitId);
            if (item == null) return cart; // rien à faire

            if (quantite <= 0)
            {
                cart.Items.Remove(item);
                _logger.LogInformation("Article supprimé (quantité=0) : {ProduitId}", produitId);
            }
            else
            {
                item.Quantite = quantite;
                _logger.LogInformation("Quantité mise à jour : {ProduitId} → {Quantite}", produitId, quantite);
            }

            await SaveCartAsync(clientId, cart);
            return cart;
        }

        // REMOVE ITEM
        public async Task<CartViewModel?> RemoveItemAsync(string clientId, int produitId)
        {
            var cart = await GetCartAsync(clientId);
            if (cart == null) return null;

            var item = cart.Items.FirstOrDefault(i => i.ProduitId == produitId);
            if (item == null) return cart;

            cart.Items.Remove(item);
            await SaveCartAsync(clientId, cart);
            _logger.LogInformation("Article supprimé manuellement : {Nom}", item.Nom);
            return cart;
        }

        // CLEAR CART
        public async Task ClearCartAsync(string clientId)
        {
            await _db.KeyDeleteAsync(clientId);
            _logger.LogInformation("Panier vidé pour {ClientId}", clientId);
        }

       
    }
}
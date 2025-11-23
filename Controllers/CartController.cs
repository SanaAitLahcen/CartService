using Microsoft.AspNetCore.Mvc;
using CartService.Services;
using CartService.models;

namespace CartService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CartController : ControllerBase
    {
        private readonly RedisCartService _cart;

        public CartController(RedisCartService cart)
        {
            _cart = cart;
        }

        [HttpGet("{clientId}")]
        public async Task<IActionResult> Get(string clientId)
        {
            var cart = await _cart.GetCartAsync(clientId);
            return cart is null
                ? NotFound(new { message = "Panier introuvable" })
                : Ok(cart);
        }

        [HttpPost("{clientId}/items")]
        public async Task<IActionResult> AddItem(string clientId, [FromBody] CartItem item)
        {
            if (item is null || item.Quantite <= 0 || item.ProduitId <= 0)
                return BadRequest(new { message = "Article invalide" });

            var cart = await _cart.AddOrUpdateItemAsync(clientId, item);
            return Ok(new { message = "Ajouté !", cart });
        }

        [HttpPut("{clientId}/items/{produitId}")]
        public async Task<IActionResult> UpdateQuantity(string clientId, int produitId, [FromBody] int quantite)
        {
            var cart = await _cart.UpdateQuantityAsync(clientId, produitId, quantite);
            if (cart is null) return NotFound(new { message = "Panier introuvable" });

            return Ok(new { message = quantite > 0 ? "Quantité mise à jour" : "Article supprimé", cart });
        }

        [HttpDelete("{clientId}/items/{produitId}")]
        public async Task<IActionResult> RemoveItem(string clientId, int produitId)
        {
            var cart = await _cart.RemoveItemAsync(clientId, produitId);
            if (cart is null) return NotFound(new { message = "Panier introuvable" });

            return Ok(new { message = "Article supprimé", cart });
        }

        [HttpDelete("{clientId}")]
        public async Task<IActionResult> Clear(string clientId)
        {
            await _cart.ClearCartAsync(clientId);
            return Ok(new { message = "Panier vidé" });
        }

        
    }
}
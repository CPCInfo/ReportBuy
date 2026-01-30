using GoogleReportBuy.Models;
using GoogleReportBuy.Services;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Text.Json;

namespace GoogleReportBuy.Controllers
{
    public class ProductController : Controller
    {
        private readonly ProductService _productService;
        private readonly EmailService _emailService;
        private readonly IConfiguration _configuration;

        public ProductController(ProductService productService, EmailService emailService, IConfiguration configuration)
        {
            _productService = productService;
            _emailService = emailService;
            _configuration = configuration;
        }

        // 商品列表
        public IActionResult List(string? category)
        {
            var products = string.IsNullOrEmpty(category)
                ? _productService.GetAvailableProducts()
                : _productService.GetProductsByCategory(category);

            ViewBag.Categories = _productService.GetCategories();
            ViewBag.CurrentCategory = category;
            return View(products);
        }

        // 商品詳情
        public IActionResult Detail(int id)
        {
            var product = _productService.GetProductById(id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }

        // 購物車頁面
        public IActionResult Cart()
        {
            var cart = GetCartFromSession();
            var model = new OrderViewModel { CartItems = cart };

            // 傳遞 Google 表單網址
            ViewBag.GoogleFormUrl = _configuration["GoogleFormUrl"];

            return View(model);
        }

        // 加入購物車
        [HttpPost]
        public IActionResult AddToCart(int productId, int quantity = 1)
        {
            var product = _productService.GetProductById(productId);
            if (product == null || !product.IsAvailable)
            {
                return Json(new { success = false, message = "商品不存在或已下架" });
            }

            var cart = GetCartFromSession();
            var existingItem = cart.FirstOrDefault(x => x.ProductId == productId);

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                cart.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    ImageUrl = product.ImageUrl,
                    Price = product.Price,
                    Quantity = quantity
                });
            }

            SaveCartToSession(cart);

            return Json(new
            {
                success = true,
                message = "已加入購物車",
                cartCount = cart.Sum(x => x.Quantity)
            });
        }

        // 更新購物車數量
        [HttpPost]
        public IActionResult UpdateCart(int productId, int quantity)
        {
            var cart = GetCartFromSession();
            var item = cart.FirstOrDefault(x => x.ProductId == productId);

            if (item != null)
            {
                if (quantity <= 0)
                {
                    cart.Remove(item);
                }
                else
                {
                    item.Quantity = quantity;
                }
                SaveCartToSession(cart);
            }

            return Json(new
            {
                success = true,
                cartCount = cart.Sum(x => x.Quantity),
                totalAmount = cart.Sum(x => x.Subtotal)
            });
        }

        // 移除購物車項目
        [HttpPost]
        public IActionResult RemoveFromCart(int productId)
        {
            var cart = GetCartFromSession();
            var item = cart.FirstOrDefault(x => x.ProductId == productId);

            if (item != null)
            {
                cart.Remove(item);
                SaveCartToSession(cart);
            }

            return Json(new
            {
                success = true,
                cartCount = cart.Sum(x => x.Quantity),
                totalAmount = cart.Sum(x => x.Subtotal)
            });
        }

        // 取得購物車數量 (AJAX)
        [HttpGet]
        public IActionResult GetCartCount()
        {
            var cart = GetCartFromSession();
            return Json(new { count = cart.Sum(x => x.Quantity) });
        }

        // 提交訂單
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitOrder(OrderViewModel model)
        {
            model.CartItems = GetCartFromSession();

            if (!model.CartItems.Any())
            {
                ModelState.AddModelError("", "購物車是空的");
                return View("Cart", model);
            }

            if (!ModelState.IsValid)
            {
                return View("Cart", model);
            }

            // 發送郵件通知
            var emailSent = await _emailService.SendOrderNotificationAsync(model);

            if (emailSent)
            {
                // 清空購物車
                SaveCartToSession(new List<CartItem>());

                TempData["SuccessMessage"] = "訂單已送出！我們已發送確認信至您的信箱。";
                return RedirectToAction("OrderSuccess");
            }
            else
            {
                TempData["ErrorMessage"] = "訂單處理時發生問題，請稍後再試或聯繫客服。";
                return View("Cart", model);
            }
        }

        // 訂單成功頁面
        public IActionResult OrderSuccess()
        {
            return View();
        }

        // Session 操作方法
        private List<CartItem> GetCartFromSession()
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson))
            {
                return new List<CartItem>();
            }
            return JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();
        }

        private void SaveCartToSession(List<CartItem> cart)
        {
            var cartJson = JsonSerializer.Serialize(cart);
            HttpContext.Session.SetString("Cart", cartJson);
        }
    }
}

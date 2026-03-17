using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StrikeBallRazor.Model;

namespace StrikeBallRazor.Pages
{
    public class UserCartModel : PageModel
    {
        public List<CartItemViewModel> CartItems { get; set; } = new();
        public decimal? TotalPrice { get; set; }
        public IActionResult OnGet()
        {
            if (HttpContext.Session.GetString("UserRole") != "Авторизированный клиент")
                return RedirectToPage("/Index");

            LoadPageData();
            return Page();
        }

        public IActionResult OnPostIncrease(string artikle)
        {
            using var db = new FootwearContext();

            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToPage("/Index");

            var cartItem = db.CartItems
                .FirstOrDefault(c => c.userId == userId && c.Article == artikle);

            var good = db.Goods.FirstOrDefault(g => g.Artikle == artikle);

            if (cartItem == null || good == null)
            {
                TempData["Error"] = "Товар не найден";
                LoadPageData();
                return Page();
            }

            // good.AmountOnStorage = остаток вне корзины
            // значит максимум, который может быть в корзине:
            // cartItem.Amount + good.AmountOnStorage
            int? maxAllowed = cartItem.Amount + good.AmountOnStorage;

            if (cartItem.Amount < maxAllowed)
            {
                cartItem.Amount += 1;
                good.AmountOnStorage -= 1;
                db.SaveChanges();
            }
            else
            {
                TempData["Error"] = "Нельзя добавить больше товара, чем есть на складе";
            }

            LoadPageData();
            return Page();
        }

        public IActionResult OnPostDecrease(string artikle)
        {
            using var db = new FootwearContext();

            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToPage("/Index");

            var cartItem = db.CartItems
                .FirstOrDefault(c => c.userId == userId && c.Article == artikle);

            var good = db.Goods.FirstOrDefault(g => g.Artikle == artikle);

            if (cartItem == null || good == null)
            {
                TempData["Error"] = "Товар не найден";
                LoadPageData();
                return Page();
            }

            if (cartItem.Amount > 1)
            {
                cartItem.Amount -= 1;
                good.AmountOnStorage += 1;
                db.SaveChanges();
            }
            else
            {
                TempData["Error"] = "Минимальное количество товара в корзине = 1";
            }

            LoadPageData();
            return Page();
        }

        public IActionResult OnPostRemove(string artikle)
        {
            using var db = new FootwearContext();

            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToPage("/Index");

            var cartItem = db.CartItems
                .FirstOrDefault(c => c.userId == userId && c.Article == artikle);

            var good = db.Goods.FirstOrDefault(g => g.Artikle == artikle);

            if (cartItem == null)
            {
                TempData["Error"] = "Товар не найден в корзине";
                LoadPageData();
                return Page();
            }

            if (good != null)
            {
                good.AmountOnStorage += cartItem.Amount;
            }

            db.CartItems.Remove(cartItem);
            db.SaveChanges();

            LoadPageData();
            return Page();
        }

        public IActionResult OnPostCreateOrder()
        {
            using var db = new FootwearContext();

            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToPage("/Index");

            var cartItems = db.CartItems
                .Where(c => c.userId == userId)
                .ToList();

            if (!cartItems.Any())
            {
                TempData["Error"] = "Корзина пуста";
                LoadPageData();
                return Page();
            }
            var rnd = new Random();
            string code;

            do
            {
                code = rnd.Next(100, 1000).ToString();
            }
            while (db.Orders.Any(o => o.RecieveCode == code));
            var order = new Order
            {
                ClientId = userId,
                DateStartOrder = DateOnly.FromDateTime(DateTime.Now),
                DateDeliver = DateOnly.FromDateTime(DateTime.Now.AddDays(3)),
                Status = "Новый",
                RecieveCode = code
            };

            db.Orders.Add(order);
            db.SaveChanges();

            foreach (var cartItem in cartItems)
            {
                var orderItem = new OrderItem
                {
                    IdOrder = order.Idorder,
                    Articke = cartItem.Article,
                    Amount = cartItem.Amount
                };

                db.OrderItems.Add(orderItem);
            }

            db.CartItems.RemoveRange(cartItems);
            db.SaveChanges();

            TempData["Success"] = $"Заказ успешно создан. Код получения: {order.RecieveCode}";
            LoadPageData();
            return Page();
        }

        private void LoadPageData()
        {
            using var db = new FootwearContext();

            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                CartItems = new List<CartItemViewModel>();
                TotalPrice = 0;
                return;
            }

            var rawCartItems = db.CartItems
                .Where(c => c.userId == userId)
                .ToList();

            var articles = rawCartItems
                .Select(c => c.Article)
                .Distinct()
                .ToList();

            var goods = db.Goods
                .Where(g => articles.Contains(g.Artikle))
                .Include(g => g.CategoryNavigation)
                .Include(g => g.ManufacturerNavigation)
                .Include(g => g.SupplierNavigation)
                .ToList();

            CartItems = rawCartItems
                .Select(c =>
                {
                    var good = goods.FirstOrDefault(g => g.Artikle == c.Article);

                    decimal? finalPrice = 0;
                    if (good != null)
                    {
                        finalPrice = good.CurrentDiscount > 0
                            ? Convert.ToDecimal( good.priceFormated)
                            : good.Price;
                    }

                    return new CartItemViewModel
                    {
                        Article = c.Article,
                        Amount = c.Amount,
                        Good = good,
                        ItemTotalPrice = finalPrice * c.Amount
                    };
                })
                .Where(x => x.Good != null)
                .ToList();

            TotalPrice = CartItems.Sum(c => c.ItemTotalPrice);
        }
    }
}

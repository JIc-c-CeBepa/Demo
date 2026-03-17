using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StrikeBallRazor.Model;

namespace StrikeBallRazor.Pages
{
    public class UserOrdersModel : PageModel
    {
        public List<OrderViewModel> Orders { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string StatusFilter { get; set; } = "Все";

        public IActionResult OnGet()
        {
            if (HttpContext.Session.GetString("UserRole") != "Авторизированный клиент")
                return RedirectToPage("/Index");

            LoadPageData();
            return Page();
        }

        public IActionResult OnPostFilter(string statusFilter)
        {
            StatusFilter = statusFilter;
            LoadPageData();
            return Page();
        }

        public IActionResult OnPostDelete(int idorder)
        {
            using var db = new FootwearContext();

            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToPage("/Index");

            var order = db.Orders.FirstOrDefault(o => o.Idorder == idorder && o.ClientId == userId);

            if (order == null)
            {
                TempData["Error"] = "Заказ не найден";
                LoadPageData();
                return Page();
            }

            if (order.Status != "Завершенный")
            {
                TempData["Error"] = "Удалить можно только завершенный заказ";
                LoadPageData();
                return Page();
            }

            var orderItems = db.OrderItems.Where(oi => oi.IdOrder == order.Idorder).ToList();

            db.OrderItems.RemoveRange(orderItems);
            db.Orders.Remove(order);
            db.SaveChanges();

            TempData["Success"] = "Заказ удален";
            LoadPageData();
            return Page();
        }

        private void LoadPageData()
        {
            using var db = new FootwearContext();

            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                Orders = new List<OrderViewModel>();
                return;
            }

            var query = db.Orders
                .Where(o => o.ClientId == userId);

            if (!string.IsNullOrWhiteSpace(StatusFilter) && StatusFilter != "Все")
            {
                query = query.Where(o => o.Status == StatusFilter);
            }

            var orders = query
                .OrderByDescending(o => o.DateStartOrder)
                .ThenByDescending(o => o.Idorder)
                .ToList();

            var orderIds = orders.Select(o => o.Idorder).ToList();

            var orderItems = db.OrderItems
                .Where(oi => oi.IdOrder != null && orderIds.Contains(oi.IdOrder.Value))
                .ToList();

            var artikles = orderItems
                .Select(oi => oi.Articke)
                .Where(a => !string.IsNullOrEmpty(a))
                .Distinct()
                .ToList();

            var goods = db.Goods
                .Where(g => artikles.Contains(g.Artikle))
                .Include(g => g.CategoryNavigation)
                .ToList();

            Orders = orders.Select(o =>
            {
                var currentItems = orderItems
                    .Where(oi => oi.IdOrder == o.Idorder)
                    .Select(oi =>
                    {
                        var good = goods.FirstOrDefault(g => g.Artikle == oi.Articke);

                        decimal price = 0;
                        if (good != null)
                            price = good.CurrentDiscount > 0 ? Convert.ToDecimal(good.priceFormated) : good.Price.Value;

                        return new OrderItemViewModel
                        {
                            Artikle = oi.Articke,
                            Amount = oi.Amount ?? 0,
                            GoodName = good?.NameGood ?? "Неизвестный товар",
                            CategoryName = good?.CategoryNavigation?.NameCategory ?? "Без категории",
                            Price = price,
                            TotalPrice = price * (oi.Amount ?? 0)
                        };
                    })
                    .ToList();

                return new OrderViewModel
                {
                    Idorder = o.Idorder,
                    DateStartOrder = o.DateStartOrder,
                    DateDeliver = o.DateDeliver,
                    Status = o.Status,
                    RecieveCode = o.RecieveCode,
                    Items = currentItems,
                    TotalPrice = currentItems.Sum(i => i.TotalPrice)
                };
            }).ToList();
        }
    }

    public class OrderViewModel
    {
        public int Idorder { get; set; }
        public DateOnly? DateStartOrder { get; set; }
        public DateOnly? DateDeliver { get; set; }
        public string? Status { get; set; }
        public string? RecieveCode { get; set; }
        public List<OrderItemViewModel> Items { get; set; } = new();
        public decimal TotalPrice { get; set; }
    }

    public class OrderItemViewModel
    {
        public string? Artikle { get; set; }
        public int Amount { get; set; }
        public string GoodName { get; set; }
        public string CategoryName { get; set; }
        public decimal Price { get; set; }
        public decimal TotalPrice { get; set; }
    }
}


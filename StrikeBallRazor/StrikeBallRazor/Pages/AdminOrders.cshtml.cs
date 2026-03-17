using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StrikeBallRazor.Model;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace StrikeBallRazor.Pages
{
    public class AdminOrdersModel : PageModel
    {
        public List<AdminOrderViewModel> Orders { get; set; } = new();

        public List<string> Users { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? UserFilter { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? StatusFilter { get; set; }

        public IActionResult OnGet()
        {
            if (HttpContext.Session.GetString("UserRole") != "Администратор")
                return RedirectToPage("/Index");

            LoadPageData();
            return Page();
        }

        public IActionResult OnPostChangeStatus(int idorder, string status)
        {
            if (HttpContext.Session.GetString("UserRole") != "Администратор")
                return RedirectToPage("/Index");

            using var db = new FootwearContext();

            var order = db.Orders.FirstOrDefault(o => o.Idorder == idorder);
            if (order == null)
            {
                TempData["Error"] = "Заказ не найден";
                LoadPageData();
                return Page();
            }

            if (order.Status == "Завершенный")
            {
                TempData["Error"] = "Статус завершенный нельзя изменить";
                LoadPageData();
                return Page();
            }

            if (status != "Новый" && status != "Завершенный")
            {
                TempData["Error"] = "Некорректный статус";
                LoadPageData();
                return Page();
            }

            order.Status = status;
            db.SaveChanges();

            TempData["Success"] = "Статус заказа обновлен";
            return RedirectToPage("/AdminOrders", new { StatusFilter });
        }

        private void LoadPageData()
        {
            using var db = new FootwearContext();
            Users = db.Users.Select(u=> u.Iduser.ToString()).ToList();
            var query = db.Orders.ToList();

            if (UserFilter != "Все")
            {
                 query = db.Orders.Where(u => u.ClientId == Convert.ToInt32(UserFilter)).ToList();
            }
            



            if (!string.IsNullOrWhiteSpace(StatusFilter) && StatusFilter != "Все")
            {
                query = query.Where(o => o.Status == StatusFilter).ToList();
            }

            var orders = query
                .OrderByDescending(o => o.DateStartOrder)
                .ThenByDescending(o => o.Idorder)
                .ToList();

            var clientIds = orders
                .Where(o => o.ClientId != null)
                .Select(o => o.ClientId!.Value)
                .Distinct()
                .ToList();

            var users = db.Users
                .Where(u => clientIds.Contains(u.Iduser))
                .ToList();

            var orderIds = orders.Select(o => o.Idorder).ToList();

            var orderItems = db.OrderItems
                .Where(oi => oi.IdOrder != null && orderIds.Contains(oi.IdOrder.Value))
                .ToList();

            var artikles = orderItems
                .Select(oi => oi.Articke)
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Distinct()
                .ToList();

            var goods = db.Goods
                .Where(g => artikles.Contains(g.Artikle))
                .Include(g => g.CategoryNavigation)
                .ToList();

            Orders = orders.Select(o =>
            {
                var client = users.FirstOrDefault(u => u.Iduser == o.ClientId);

                var items = orderItems
                    .Where(oi => oi.IdOrder == o.Idorder)
                    .Select(oi =>
                    {
                        var good = goods.FirstOrDefault(g => g.Artikle == oi.Articke);

                        decimal price = 0;
                        if (good != null)
                            price = good.CurrentDiscount > 0 ? Convert.ToDecimal( good.priceFormated) : good.Price.Value;

                        return new AdminOrderItemViewModel
                        {
                            Artikle = oi.Articke,
                            GoodName = good?.NameGood ?? "Неизвестный товар",
                            CategoryName = good?.CategoryNavigation?.NameCategory ?? "Без категории",
                            Amount = oi.Amount ?? 0,
                            Price = price,
                            TotalPrice = price * (oi.Amount ?? 0)
                        };
                    })
                    .ToList();

                return new AdminOrderViewModel
                {
                    Idorder = o.Idorder,
                    ClientName = client?.FirstName ?? client?.Login ?? "Неизвестный пользователь",
                    ClientEmail = client?.Login ?? "",
                    DateStartOrder = o.DateStartOrder,
                    DateDeliver = o.DateDeliver,
                    RecieveCode = o.RecieveCode,
                    Status = o.Status ?? "Новый",
                    Items = items,
                    TotalPrice = items.Sum(i => i.TotalPrice)
                };
            }).ToList();
        }
    }

    public class AdminOrderViewModel
    {
        public int Idorder { get; set; }
        public string ClientName { get; set; } = "";
        public string ClientEmail { get; set; } = "";
        public DateOnly? DateStartOrder { get; set; }
        public DateOnly? DateDeliver { get; set; }
        public string? RecieveCode { get; set; }
        public string Status { get; set; } = "Новый";
        public List<AdminOrderItemViewModel> Items { get; set; } = new();
        public decimal TotalPrice { get; set; }
    }

    public class AdminOrderItemViewModel
    {
        public string? Artikle { get; set; }
        public string GoodName { get; set; } = "";
        public string CategoryName { get; set; } = "";
        public int Amount { get; set; }
        public decimal Price { get; set; }
        public decimal TotalPrice { get; set; }
    }
}

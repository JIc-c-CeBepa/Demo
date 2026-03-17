using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StrikeBallRazor.Model;
using System;

namespace StrikeBallRazor.Pages
{
    public class CatalogGoodsModel : PageModel
    {

        
        public List<Good> Goods { get; set; } = new();
        public bool IsAuthorizedClient { get; set; }

        public string PageTitle { get; set; } = "Гостевой каталог";
        public void OnGet()
        {
            LoadPageData();
            using var db = new FootwearContext();
            User user = db.Users.Include(u=> u.RoleNavigation).FirstOrDefault(u => u.Iduser == HttpContext.Session.GetInt32("UserId"));
            PageTitle = $"{PageTitle} {user.FirstName} {user.LastName} {user.Patronomyic} Роль {user.RoleNavigation.NameRole}";
        }

        public IActionResult OnPostAddToCart(string Artikle)
        {
            using var db = new FootwearContext();
            User user = db.Users.FirstOrDefault(u=> u.Iduser == HttpContext.Session.GetInt32("UserId"));
            PageTitle = $"Гостевой каталог {user.FirstName} {user.LastName} {user.Patronomyic} Роль";
            var good = db.Goods.FirstOrDefault(g => g.Artikle == Artikle);

            if (good.AmountOnStorage == 0)
            {
                TempData["Error"] = "Товар закончился на складе";
                LoadPageData();
                return Page();
            }

            CartItemcs cartItemcs = db.CartItems.FirstOrDefault(c => c.Article == Artikle && c.userId == user.Iduser);
            if (cartItemcs != null)
            {
                cartItemcs.Amount += 1;
                good.AmountOnStorage -= 1;
                db.SaveChanges();
                LoadPageData();
                return Page();
            }
            cartItemcs = new CartItemcs
            {
                Article = Artikle,
                userId = user.Iduser,
                Amount = 1
            };
            db.CartItems.Add(cartItemcs);
            good.AmountOnStorage -=1;
            db.SaveChanges();
            

            LoadPageData();
            return Page();
        }

        private void LoadPageData()
        {
            using var db = new FootwearContext();

            var role = HttpContext.Session.GetString("UserRole");

            IsAuthorizedClient = role == "Авторизированный клиент";

            if (IsAuthorizedClient)
                PageTitle = "Каталог пользователя";
            else
                PageTitle = "Гостевой каталог";

            Goods = db.Goods
                .Include(g => g.CategoryNavigation)
                .Include(g => g.SupplierNavigation)
                .Include(g => g.ManufacturerNavigation)
                .ToList();
        }

        public IActionResult OnPostUserOrders()
        {
            return RedirectToPage("/UserOrders");
        }

        public IActionResult OnPostCart()
        {
            return RedirectToPage("/UserCart");
        }
    }
}

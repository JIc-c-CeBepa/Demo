using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StrikeBallRazor.Model;

namespace StrikeBallRazor.Pages
{
    public class AdminGoodsModel : PageModel
    {
        public List<Good> Goods { get; set; } = new();
        public List<string> Manufacturers { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? ManufacturerFilter { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? SortOrder { get; set; }

        public IActionResult OnGet()
        {
            if (HttpContext.Session.GetString("UserRole") != "Администратор")
                return RedirectToPage("/Index");

            LoadPageData();
            return Page();
        }

        private void LoadPageData()
        {
            using var db = new FootwearContext();

            Manufacturers = db.Manufacturers
                .Select(m => m.NameManufacturer)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            var query = db.Goods
                .Include(g => g.CategoryNavigation)
                .Include(g => g.ManufacturerNavigation)
                .Include(g => g.SupplierNavigation)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(Search))
            {
                string s = Search.ToLower();

                query = query.Where(g =>
                    (g.NameGood != null && g.NameGood.ToLower().Contains(s)) ||
                    (g.Description != null && g.Description.ToLower().Contains(s)) ||
                    (g.Artikle != null && g.Artikle.ToLower().Contains(s)) ||
                    (g.Unit != null && g.Unit.ToLower().Contains(s)) ||
                    (g.CategoryNavigation != null && g.CategoryNavigation.NameCategory.ToLower().Contains(s)) ||
                    (g.ManufacturerNavigation != null && g.ManufacturerNavigation.NameManufacturer.ToLower().Contains(s)) ||
                    (g.SupplierNavigation != null && g.SupplierNavigation.NameSupplier.ToLower().Contains(s))
                );
            }

            if (!string.IsNullOrWhiteSpace(ManufacturerFilter) && ManufacturerFilter != "Все")
            {
                query = query.Where(g =>
                    g.ManufacturerNavigation != null &&
                    g.ManufacturerNavigation.NameManufacturer == ManufacturerFilter);
            }

            query = SortOrder switch
            {
                "price_asc" => query.OrderBy(g => g.Price),
                "price_desc" => query.OrderByDescending(g => g.Price),
                _ => query.OrderBy(g => g.NameGood)
            };

            Goods = query.ToList();
        }
    }
}

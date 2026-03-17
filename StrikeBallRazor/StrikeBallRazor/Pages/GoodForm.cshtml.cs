using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using StrikeBallRazor.Model;

namespace StrikeBallRazor.Pages
{
    public class GoodFormModel : PageModel
    {
        [BindProperty]
        public Good Good { get; set; } = new();

        [BindProperty]
        public IFormFile? PhotoFile { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? artikle { get; set; }

        public bool IsEditMode => !string.IsNullOrWhiteSpace(artikle);

        public List<SelectListItem> Categories { get; set; } = new();
        public List<SelectListItem> Manufacturers { get; set; } = new();
        public List<SelectListItem> Suppliers { get; set; } = new();

        public IActionResult OnGet()
        {
            if (HttpContext.Session.GetString("UserRole") != "Администратор")
                return RedirectToPage("/Index");

            LoadLists();

            using var db = new FootwearContext();

            if (IsEditMode)
            {
                Good = db.Goods.FirstOrDefault(g => g.Artikle == artikle);
                if (Good == null)
                    return RedirectToPage("/AdminGoods");
            }
            else
            {
                Good = new Good();
                Good.Artikle = GenerateArtikle();
                Good.Unit = "шт.";
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            if (HttpContext.Session.GetString("UserRole") != "Администратор")
                return RedirectToPage("/Index");

            LoadLists();

            if (string.IsNullOrWhiteSpace(Good.Artikle))
                Good.Artikle = GenerateArtikle();

            Good.Unit = "шт.";

            ValidateGood();

            if (!ModelState.IsValid)
                return Page();

            using var db = new FootwearContext();

            if (IsEditMode)
            {
                var oldGood = db.Goods.FirstOrDefault(g => g.Artikle == Good.Artikle);
                if (oldGood == null)
                    return RedirectToPage("/AdminGoods");

                oldGood.NameGood = Good.NameGood.Trim();
                oldGood.Description = Good.Description.Trim();
                oldGood.Price = Good.Price;
                oldGood.CurrentDiscount = Good.CurrentDiscount;
                oldGood.AmountOnStorage = Good.AmountOnStorage;
                oldGood.Unit = "шт.";
                oldGood.Category = Good.Category;
                oldGood.Manufacturer = Good.Manufacturer;
                oldGood.Supplier = Good.Supplier;

                if (PhotoFile != null && PhotoFile.Length > 0)
                {
                    using var ms = new MemoryStream();
                    PhotoFile.CopyTo(ms);
                    oldGood.Photo = ms.ToArray();
                }

                db.SaveChanges();
            }
            else
            {
                Good.NameGood = Good.NameGood.Trim();
                Good.Description = Good.Description.Trim();
                Good.Unit = "шт.";

                if (PhotoFile != null && PhotoFile.Length > 0)
                {
                    using var ms = new MemoryStream();
                    PhotoFile.CopyTo(ms);
                    Good.Photo = ms.ToArray();
                }

                db.Goods.Add(Good);
                db.SaveChanges();
            }

            return RedirectToPage("/AdminGoods");
        }

        public IActionResult OnPostDeletePhoto()
        {
            if (HttpContext.Session.GetString("UserRole") != "Администратор")
                return RedirectToPage("/Index");

            using var db = new FootwearContext();

            var oldGood = db.Goods.FirstOrDefault(g => g.Artikle == Good.Artikle);
            if (oldGood == null)
                return RedirectToPage("/AdminGoods");

            oldGood.Photo = null;
            db.SaveChanges();

            return RedirectToPage("/GoodForm", new { artikle = Good.Artikle });
        }

        private void ValidateGood()
        {
            if (string.IsNullOrWhiteSpace(Good.NameGood))
                ModelState.AddModelError("Good.NameGood", "Введите название товара");

            if (string.IsNullOrWhiteSpace(Good.Description))
                ModelState.AddModelError("Good.Description", "Введите описание товара");

            if (Good.Price <= 0 )
                ModelState.AddModelError("Good.Price", "Цена должна быть больше 0");

            if (Good.AmountOnStorage <= 0)
                ModelState.AddModelError("Good.AmountOnStorage", "Количество на складе не может быть меньше 0");

            if (Good.CurrentDiscount < 0)
                ModelState.AddModelError("Good.CurrentDiscount", "Скидка не может быть меньше 0");

            if (Good.CurrentDiscount > 99)
                ModelState.AddModelError("Good.CurrentDiscount", "Скидка не может быть больше 99");

            // если хочешь, чтобы скидка была либо 0, либо от 1 до 99
            if (Good.CurrentDiscount != 0 && (Good.CurrentDiscount < 1 || Good.CurrentDiscount > 99))
                ModelState.AddModelError("Good.CurrentDiscount", "Скидка должна быть 0 или от 1 до 99");

            if (Good.Category == null || Good.Category == 0)
                ModelState.AddModelError("Good.Category", "Выберите категорию");

            if (Good.Manufacturer == null || Good.Manufacturer == 0)
                ModelState.AddModelError("Good.Manufacturer", "Выберите производителя");

            if (Good.Supplier == null || Good.Supplier == 0)
                ModelState.AddModelError("Good.Supplier", "Выберите поставщика");
        }

        private void LoadLists()
        {
            using var db = new FootwearContext();

            Categories = db.Categories
                .Select(x => new SelectListItem
                {
                    Value = x.Idcategory.ToString(),
                    Text = x.NameCategory
                })
                .ToList();

            Manufacturers = db.Manufacturers
                .Select(x => new SelectListItem
                {
                    Value = x.Idmanufacturer.ToString(),
                    Text = x.NameManufacturer
                })
                .ToList();

            Suppliers = db.Suppliers
                .Select(x => new SelectListItem
                {
                    Value = x.Idsupplier.ToString(),
                    Text = x.NameSupplier
                })
                .ToList();
        }

        private string GenerateArtikle()
        {
            using var db = new FootwearContext();
            var rnd = new Random();
            string newArtikle;

            do
            {
                newArtikle = rnd.Next(100000, 999999).ToString();
            }
            while (db.Goods.Any(g => g.Artikle == newArtikle));

            return newArtikle;
        }
    }
}
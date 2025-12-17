using Blogs.Data;
using Blogs.Models;
using Blogs.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Blogs.Controllers
{
    public class PostController : Controller
    {
        private readonly AppDbContext _contaxt;
        private readonly IWebHostEnvironment _webHostEnviroment;
        private readonly string[] _allowedExtension = {".jpg",".jpeg",".png"};

        public PostController(AppDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _contaxt = context;
            _webHostEnviroment = webHostEnvironment;
        }
        [HttpGet]
        
        public IActionResult Index(int? categoryId)
        {
            var postQuery = _contaxt.Posts.Include(x => x.Category).AsQueryable();

            if (categoryId.HasValue)
            {
                postQuery = postQuery.Where(p => p.CategoryId == categoryId);
            }

            var posts = postQuery.ToList();

            ViewBag.Categories = _contaxt.Categories.ToList();

            return View(posts);
        }

        [HttpGet]
        public async Task<IActionResult> Detail(int id)
        {
            if (id == null)
            {
                return NotFound();
            }
            var post = _contaxt.Posts.Include(p=>p.Category).Include(p=>p.Comments).FirstOrDefault(p=>p.Id == id);
            if (post == null)
            {
                return NotFound();
            }
            return View(post);
        }
        [Authorize(Roles = "Admin")]


        public IActionResult Create()
        {
            var postViewModel = new PostViewModel();
            postViewModel.Categories = _contaxt.Categories.Select(c=>
                new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name,
                }              
            ).ToList();
            return View(postViewModel);
        }
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create (PostViewModel postViewModel)
        {
            if (ModelState.IsValid)
            {
                var inputFileExtention = Path.GetExtension(postViewModel.FeatureImage.FileName).ToLower();
                bool isAllowed = _allowedExtension.Contains(inputFileExtention);
                if (!isAllowed)
                {
                    ModelState.AddModelError("", "Invalid Image Format. Allowed Format are .jpg,.jpeg,.png");
                    return View(postViewModel);
                }
                postViewModel.Post.FeatureImagePath = await UploadFileToFolder(postViewModel.FeatureImage);
                await _contaxt.Posts.AddAsync(postViewModel.Post);
                await _contaxt.SaveChangesAsync();
                return RedirectToAction("Index");
            }
            postViewModel.Categories = _contaxt.Categories.Select(c =>
                new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name,
                }
            ).ToList();
            return View(postViewModel);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]

        public async Task<IActionResult> Edit(int id)
        {
            if (id == null)
            {
                return NotFound();
            }
            var postFromDb = await _contaxt.Posts.FirstOrDefaultAsync(p => p.Id == id);
            if (postFromDb == null)
            {
                return NotFound();
            }
            EditViewModel editViewModel = new EditViewModel
            {
                Post = postFromDb,
                Categories = _contaxt.Categories.Select(c =>
                new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name,
                }
            ).ToList()
            };
            return View(editViewModel);
        }
        [HttpPost]
        [Authorize(Roles = "Admin")]

        public async Task<IActionResult> Edit(EditViewModel editViewModel)
        {
            if (!ModelState.IsValid)
            {
                return View(editViewModel);
            }
            var postFromDb = await _contaxt.Posts.AsNoTracking().FirstOrDefaultAsync(p=>p.Id == editViewModel.Post.Id);

            if (postFromDb == null)
            {
                return NotFound();
            }
            if(editViewModel.FeatureImage != null)
            {
                var inputFileExtention = Path.GetExtension(editViewModel.FeatureImage.FileName).ToLower();
                bool isAllowed = _allowedExtension.Contains(inputFileExtention);
                if (!isAllowed)
                {
                    ModelState.AddModelError("", "Invalid Image Format. Allowed Format are .jpg,.jpeg,.png");
                    return View(editViewModel);
                }
                var existingFilePath = Path.Combine(_webHostEnviroment.WebRootPath, "images", Path.GetFileName(postFromDb.FeatureImagePath));
                if (System.IO.File.Exists(existingFilePath))
                {
                    System.IO.File.Delete(existingFilePath);
                }
                editViewModel.Post.FeatureImagePath = await UploadFileToFolder(editViewModel.FeatureImage);
            }
            else
            {
                editViewModel.Post.FeatureImagePath = postFromDb.FeatureImagePath;
            }
            _contaxt.Posts.Update(editViewModel.Post);
            await _contaxt.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]

        public async Task<IActionResult> Delete(int id)
        {
            var postFromDb = await _contaxt.Posts.FirstOrDefaultAsync(p => p.Id == id);
            if(postFromDb == null)
            {
                return NotFound();
            }
            return View(postFromDb);
        }
        [HttpPost]
        [Authorize(Roles = "Admin")]

        public async Task<IActionResult> DeleteConfirm(int id)
        {
            var postFromDb = await _contaxt.Posts.FirstOrDefaultAsync(p => p.Id == id);
            if (string.IsNullOrEmpty(postFromDb.FeatureImagePath))
            {
                var existingFilePath = Path.Combine(_webHostEnviroment.WebRootPath, "images", Path.GetFileName(postFromDb.FeatureImagePath));
                if (System.IO.File.Exists(existingFilePath))
                {
                    System.IO.File.Delete(existingFilePath);
                }
            }
            _contaxt.Posts.Remove(postFromDb);
            _contaxt.SaveChanges();
            return RedirectToAction("Index");
        }
        [Authorize]

        public JsonResult AddComment([FromBody]Comment comment)
        {
            comment.CommentDate = DateTime.Now;
            _contaxt.Comments.Add(comment);
            _contaxt.SaveChanges();
            return Json(new
            {
                username = comment.UserName,
                commentDate = comment.CommentDate.ToString("MMMM dd,yyyy"),
                contant = comment.Content
            });
        }
        private async Task<string> UploadFileToFolder(IFormFile file)
        {
            var inputFileExtension = Path.GetExtension(file.FileName);
            var fileName = Guid.NewGuid().ToString()+inputFileExtension;
            var wwwRootPath = _webHostEnviroment.WebRootPath;
            var imagesFolderPath = Path.Combine(wwwRootPath, "images");
            if (!Directory.Exists(imagesFolderPath))
            {
                Directory.CreateDirectory(imagesFolderPath);
            }
            var filePath = Path.Combine(imagesFolderPath, fileName);
            try
            {
                await using(var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }
            }
            catch(Exception ex) 
            {
                return "Error Uploading Images : "+ex.Message;
            }
            return "/images/"+fileName;
        }
    }
}

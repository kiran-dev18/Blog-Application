using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Blogs.Models
{
    public class Post
    {
        [Key]
        public int Id { get; set; }
        [Required(ErrorMessage ="The Title is Require")]
        [MaxLength(400,ErrorMessage ="The titel can not exceed 400 characters")]
        public string Title { get; set; }
        [Required(ErrorMessage = "The Content is Require")]
        public string Content { get; set; }
        [Required(ErrorMessage = "The Author is Require")]
        [MaxLength(100, ErrorMessage = "The titel can not exceed 100 characters")]
        public string Author { get; set; }
        [ValidateNever]
        public string FeatureImagePath { get; set; }
        [DataType(DataType.Date)]
        public DateTime PublishedDate { get; set; } = DateTime.Now;
        [ForeignKey("Category")]
        public int CategoryId  {get; set; }
        [ValidateNever]
        public Category Category { get; set; }
        [ValidateNever]
        public ICollection<Comment> Comments { get; set; }
    }
}

using Blogifier.Data;
using Blogifier.Shared;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Blogifier.Newsletters;

public class NewsletterProvider(AppDbContext dbContext) : AppProvider<Newsletter, int>(dbContext)
{

  public async Task<IEnumerable<NewsletterDto>> GetItemsAsync()
  {
    var query = _dbContext.Newsletters
       .AsNoTracking()
       .Include(n => n.Post)
       .OrderByDescending(n => n.CreatedAt);
    return await query.SelectNewsletter().ToListAsync();
  }

  public async Task<NewsletterDto?> FirstOrDefaultByPostIdAsync(int postId)
  {
    var query = _dbContext.Newsletters
       .Where(m => m.PostId == postId);
    return await query.SelectNewsletter().FirstOrDefaultAsync();
  }

  public async Task AddAsync(int postId, bool success)
  {
    var entry = new Newsletter
    {
      PostId = postId,
      Success = success,
    };
    await AddAsync(entry);
  }

  public async Task UpdateAsync(int id, bool success)
  {
    await _dbContext.Newsletters
      .Where(m => m.Id == id)
      .ExecuteUpdateAsync(setters =>
        setters.SetProperty(b => b.Success, success));
  }
}

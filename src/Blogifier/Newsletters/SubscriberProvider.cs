using Blogifier.Data;
using Blogifier.Shared;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Blogifier.Newsletters;

public class SubscriberProvider(AppDbContext dbContext) : AppProvider<Subscriber, int>(dbContext)
{

  public async Task<IEnumerable<SubscriberDto>> GetItemsAsync()
  {
    var query = _dbContext.Subscribers
     .AsNoTracking()
     .OrderByDescending(n => n.CreatedAt);
    return await query.SelectSubscriber().ToListAsync();
  }

  public async Task<int> ApplyAsync(SubscriberApplyDto input)
  {

    if (await _dbContext.Subscribers.AnyAsync(m => m.Email == input.Email))
      return 0;
    else
    {
      var data = input.ToSubscriber();
      _dbContext.Subscribers.Add(data);
      await _dbContext.SaveChangesAsync();
      return 1;
    }
  }
}

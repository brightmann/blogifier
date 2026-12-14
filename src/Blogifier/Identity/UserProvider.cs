using Blogifier.Data;
using Blogifier.Shared;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Blogifier.Identity;

public class UserProvider(AppDbContext dbContext)
{
  private readonly AppDbContext _dbContext = dbContext;

  public async Task<UserInfo> FindAsync(int id)
  {
    var query = _dbContext.Users
      .AsNoTracking()
      .Where(m => m.Id == id);
    return await query.FirstAsync();
  }

  public async Task<UserDto> FirstByIdAsync(int id)
  {
    var query = _dbContext.Users
      .AsNoTracking()
      .Where(m => m.Id == id);
    return await query.SelectUser().FirstAsync();
  }

  public async Task<IEnumerable<UserInfoDto>> GetAsync()
  {
    var query = _dbContext.Users
      .AsNoTracking();
    return await query.SelectUserInfo().ToListAsync();
  }

  public async Task<UserInfoDto?> GetAsync(int id)
  {
    var query = _dbContext.Users
      .AsNoTracking()
      .Where(m => m.Id == id);
    return await query.SelectUserInfo().FirstOrDefaultAsync();
  }
}

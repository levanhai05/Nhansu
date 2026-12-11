using Microsoft.EntityFrameworkCore;
using QLNhanSu.Data;
using QLNhanSu.DTOs;
using QLNhanSu.Exceptions;
using QLNhanSu.Models;

namespace QLNhanSu.Services
{
    public interface ILeaveQuotaService
    {
        Task<List<LeaveTypeConfigDto>> GetLeaveTypesAsync(bool includeInactive = false);
        Task UpdateLeaveTypeAsync(int id, LeaveTypeUpdateDto dto);
        Task<List<LeavePolicyConfigDto>> GetPoliciesAsync();
        Task UpdatePolicyAsync(int id, LeavePolicyUpdateDto dto);
        Task<LeaveBalanceDto> GetMyBalanceAsync(int year);
        Task<List<LeaveBalanceDto>> GetAllBalancesAsync(int year, int? departmentId = null, string? staffGroup = null, string? searchTerm = null);
        Task<LeaveBalance> EnsureBalanceAsync(int employeeId, int year, int? actorUserId = null);
        Task<LeaveBalanceDto> AdjustBalanceAsync(LeaveBalanceAdjustDto dto);
        Task<int> InitializeYearForAllAsync(int year);
        Task<List<LeaveBalanceHistoryDto>> GetHistoriesAsync(int? employeeId = null, int? year = null);
    }

    public class LeaveQuotaService : ILeaveQuotaService
    {
        private readonly AppDbContext _db;
        private readonly CurrentUserService _current;

        public LeaveQuotaService(AppDbContext db, CurrentUserService current)
        {
            _db = db;
            _current = current;
        }

        public async Task<List<LeaveTypeConfigDto>> GetLeaveTypesAsync(bool includeInactive = false)
        {
            await _current.GetAsync();
            var q = _db.LeaveTypeConfigs.AsNoTracking();
            if (!includeInactive) q = q.Where(x => x.IsActive);
            return await q.OrderBy(x => x.Id).Select(x => new LeaveTypeConfigDto
            {
                Id = x.Id,
                Code = x.Code,
                Name = x.Name,
                IsPaid = x.IsPaid,
                DeductsAnnualQuota = x.DeductsAnnualQuota,
                RequiresEvidence = x.RequiresEvidence,
                MaxDaysPerRequest = x.MaxDaysPerRequest,
                Description = x.Description,
                IsActive = x.IsActive
            }).ToListAsync();
        }

        public async Task UpdateLeaveTypeAsync(int id, LeaveTypeUpdateDto dto)
        {
            var actor = await _current.GetAsync();
            if (actor.Role != "Admin")
                throw new AppException("Chỉ Admin được cấu hình loại nghỉ phép.", 403);

            var item = await _db.LeaveTypeConfigs.FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new NotFoundException($"Không tìm thấy loại nghỉ phép Id = {id}.");

            // Giữ tính toàn vẹn nghiệp vụ: loại phép Unpaid không được trừ phép năm
            if (item.Code == "Unpaid" && dto.DeductsAnnualQuota)
                throw new BadRequestException("Nghỉ không hưởng lương không được phép trừ vào hạn mức phép năm.");

            item.Name = dto.Name.Trim();
            item.IsPaid = item.Code == "Unpaid" ? false : dto.IsPaid;
            item.DeductsAnnualQuota = item.Code == "Unpaid" ? false : dto.DeductsAnnualQuota;
            item.RequiresEvidence = dto.RequiresEvidence;
            item.MaxDaysPerRequest = dto.MaxDaysPerRequest;
            item.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
            item.IsActive = dto.IsActive;

            await _db.SaveChangesAsync();
        }

        public async Task<List<LeavePolicyConfigDto>> GetPoliciesAsync()
        {
            var actor = await _current.GetAsync();
            if (actor.Role is not ("Admin" or "HR"))
                throw new AppException("Bạn không có quyền xem cấu hình chính sách phép.", 403);

            return await _db.LeavePolicyConfigs.AsNoTracking().OrderBy(x => x.Id)
                .Select(x => new LeavePolicyConfigDto
                {
                    Id = x.Id,
                    StaffGroup = x.StaffGroup,
                    BaseAnnualDays = x.BaseAnnualDays,
                    SeniorityStepYears = x.SeniorityStepYears,
                    SeniorityBonusDays = x.SeniorityBonusDays,
                    ProrateNewHires = x.ProrateNewHires,
                    MaxCarryOverDays = x.MaxCarryOverDays,
                    IsActive = x.IsActive,
                    Note = x.Note
                }).ToListAsync();
        }

        public async Task UpdatePolicyAsync(int id, LeavePolicyUpdateDto dto)
        {
            var actor = await _current.GetAsync();
            if (actor.Role != "Admin")
                throw new AppException("Chỉ Admin được chỉnh sửa chính sách phép năm.", 403);

            var policy = await _db.LeavePolicyConfigs.FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new NotFoundException($"Không tìm thấy chính sách phép Id = {id}.");

            policy.BaseAnnualDays = dto.BaseAnnualDays;
            policy.SeniorityStepYears = dto.SeniorityStepYears;
            policy.SeniorityBonusDays = dto.SeniorityBonusDays;
            policy.ProrateNewHires = dto.ProrateNewHires;
            policy.MaxCarryOverDays = dto.MaxCarryOverDays;
            policy.IsActive = dto.IsActive;
            policy.Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();

            await _db.SaveChangesAsync();
        }

        public async Task<LeaveBalanceDto> GetMyBalanceAsync(int year)
        {
            ValidateYear(year);
            var actor = await _current.GetAsync();
            var empId = await _current.EmployeeIdAsync(actor.Id);
            await EnsureBalanceAsync(empId, year, actor.Id);
            var list = await BuildBalanceDtosAsync(year, empId, null, null, null);
            return list.First();
        }

        public async Task<List<LeaveBalanceDto>> GetAllBalancesAsync(
            int year, int? departmentId = null, string? staffGroup = null, string? searchTerm = null)
        {
            ValidateYear(year);
            var actor = await _current.GetAsync();
            if (actor.Role is not ("Admin" or "HR"))
                throw new AppException("Bạn không có quyền xem bảng phép toàn trường.", 403);

            // Đảm bảo các nhân viên đang hoạt động đều có bản ghi số dư năm
            var activeIds = await _db.Employees.AsNoTracking()
                .Where(e => e.IsActive)
                .Select(e => e.Id)
                .ToListAsync();

            var existingIds = await _db.LeaveBalances.AsNoTracking()
                .Where(b => b.Year == year)
                .Select(b => b.EmployeeId)
                .ToListAsync();

            var missingIds = activeIds.Except(existingIds).ToList();
            if (missingIds.Count > 0)
            {
                foreach (var id in missingIds)
                    await EnsureBalanceAsync(id, year, actor.Id);
            }

            return await BuildBalanceDtosAsync(year, null, departmentId, staffGroup, searchTerm);
        }

        public async Task<LeaveBalance> EnsureBalanceAsync(int employeeId, int year, int? actorUserId = null)
        {
            ValidateYear(year);
            var existing = await _db.LeaveBalances
                .FirstOrDefaultAsync(b => b.EmployeeId == employeeId && b.Year == year);
            if (existing != null) return existing;

            var employee = await _db.Employees.AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == employeeId)
                ?? throw new NotFoundException($"Không tìm thấy nhân viên Id = {employeeId}.");

            var policy = await _db.LeavePolicyConfigs.AsNoTracking()
                .FirstOrDefaultAsync(p => p.StaffGroup == employee.StaffGroup && p.IsActive)
                ?? new LeavePolicyConfig { StaffGroup = employee.StaffGroup };

            var (baseDays, seniorityDays) = CalculateEntitlement(employee.HireDate, year, policy);

            var balance = new LeaveBalance
            {
                EmployeeId = employeeId,
                Year = year,
                BaseEntitledDays = baseDays,
                SeniorityDays = seniorityDays,
                CarriedOverDays = 0m,
                AdjustedDays = 0m,
                UsedDays = 0m,
                UpdatedAtUtc = DateTime.UtcNow
            };

            _db.LeaveBalances.Add(balance);
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                _db.Entry(balance).State = EntityState.Detached;
                var concurrent = await _db.LeaveBalances
                    .FirstOrDefaultAsync(b => b.EmployeeId == employeeId && b.Year == year);
                if (concurrent != null) return concurrent;
                throw;
            }

            _db.LeaveBalanceHistories.Add(new LeaveBalanceHistory
            {
                EmployeeId = employeeId,
                Year = year,
                ChangeType = "Init",
                DaysDelta = baseDays + seniorityDays,
                BalanceBefore = 0m,
                BalanceAfter = baseDays + seniorityDays,
                Reason = $"Khởi tạo phép năm {year} (Cơ bản: {baseDays}, Thâm niên: {seniorityDays}).",
                ChangedByUserId = actorUserId,
                CreatedAtUtc = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();

            return balance;
        }

        public async Task<LeaveBalanceDto> AdjustBalanceAsync(LeaveBalanceAdjustDto dto)
        {
            ValidateYear(dto.Year);
            var actor = await _current.GetAsync();
            if (actor.Role is not ("Admin" or "HR"))
                throw new AppException("Chỉ Admin hoặc HR được điều chỉnh hạn mức phép.", 403);

            if (dto.DaysDelta == 0)
                throw new BadRequestException("Số ngày điều chỉnh phải khác 0.");

            await using var tx = await _db.Database.BeginTransactionAsync();
            var bal = await EnsureBalanceAsync(dto.EmployeeId, dto.Year, actor.Id);

            var beforeRemaining = bal.RemainingDays;
            var newTotalEntitled = bal.BaseEntitledDays + bal.SeniorityDays + bal.CarriedOverDays + bal.AdjustedDays + dto.DaysDelta;
            if (newTotalEntitled < bal.UsedDays)
                throw new BadRequestException($"Không thể giảm quá số phép đã sử dụng ({bal.UsedDays} ngày).");

            bal.AdjustedDays += dto.DaysDelta;
            bal.UpdatedAtUtc = DateTime.UtcNow;

            _db.LeaveBalanceHistories.Add(new LeaveBalanceHistory
            {
                EmployeeId = dto.EmployeeId,
                Year = dto.Year,
                ChangeType = dto.DaysDelta > 0 ? "ManualAdd" : "ManualDeduct",
                DaysDelta = dto.DaysDelta,
                BalanceBefore = beforeRemaining,
                BalanceAfter = beforeRemaining + dto.DaysDelta,
                Reason = dto.Reason.Trim(),
                ChangedByUserId = actor.Id,
                CreatedAtUtc = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return (await BuildBalanceDtosAsync(dto.Year, dto.EmployeeId, null, null, null)).First();
        }

        public async Task<int> InitializeYearForAllAsync(int year)
        {
            ValidateYear(year);
            var actor = await _current.GetAsync();
            if (actor.Role is not ("Admin" or "HR"))
                throw new AppException("Chỉ Admin hoặc HR được khởi tạo phép năm.", 403);

            var employees = await _db.Employees.AsNoTracking().Where(e => e.IsActive).ToListAsync();
            var policies = await _db.LeavePolicyConfigs.AsNoTracking().Where(p => p.IsActive).ToListAsync();
            int count = 0;

            foreach (var emp in employees)
            {
                var bal = await EnsureBalanceAsync(emp.Id, year, actor.Id);
                var policy = policies.FirstOrDefault(p => p.StaffGroup == emp.StaffGroup)
                    ?? new LeavePolicyConfig { StaffGroup = emp.StaffGroup };
                var (baseDays, seniorityDays) = CalculateEntitlement(emp.HireDate, year, policy);

                if (bal.BaseEntitledDays != baseDays || bal.SeniorityDays != seniorityDays)
                {
                    var before = bal.RemainingDays;
                    var delta = (baseDays + seniorityDays) - (bal.BaseEntitledDays + bal.SeniorityDays);
                    if (bal.TotalEntitledDays + delta >= bal.UsedDays)
                    {
                        bal.BaseEntitledDays = baseDays;
                        bal.SeniorityDays = seniorityDays;
                        bal.UpdatedAtUtc = DateTime.UtcNow;
                        _db.LeaveBalanceHistories.Add(new LeaveBalanceHistory
                        {
                            EmployeeId = emp.Id,
                            Year = year,
                            ChangeType = "SenioritySync",
                            DaysDelta = delta,
                            BalanceBefore = before,
                            BalanceAfter = before + delta,
                            Reason = $"Đồng bộ thâm niên & chính sách phép năm {year}.",
                            ChangedByUserId = actor.Id,
                            CreatedAtUtc = DateTime.UtcNow
                        });
                    }
                }
                count++;
            }

            await _db.SaveChangesAsync();
            return count;
        }

        public async Task<List<LeaveBalanceHistoryDto>> GetHistoriesAsync(int? employeeId = null, int? year = null)
        {
            var actor = await _current.GetAsync();
            int? targetEmployeeId = employeeId;
            if (actor.Role == "User")
                targetEmployeeId = await _current.EmployeeIdAsync(actor.Id);

            var q = _db.LeaveBalanceHistories
                .AsNoTracking()
                .Include(h => h.Employee)
                .Include(h => h.ChangedByUser)
                .AsQueryable();

            if (targetEmployeeId.HasValue)
                q = q.Where(h => h.EmployeeId == targetEmployeeId.Value);

            if (year.HasValue)
                q = q.Where(h => h.Year == year.Value);

            return await q
                .OrderByDescending(h => h.CreatedAtUtc)
                .ThenByDescending(h => h.Id)
                .Take(200)
                .Select(h => new LeaveBalanceHistoryDto
                {
                    Id = h.Id,
                    EmployeeId = h.EmployeeId,
                    EmployeeName = h.Employee != null ? h.Employee.FullName : "",
                    Year = h.Year,
                    ChangeType = h.ChangeType,
                    DaysDelta = h.DaysDelta,
                    BalanceBefore = h.BalanceBefore,
                    BalanceAfter = h.BalanceAfter,
                    LeaveRequestId = h.LeaveRequestId,
                    Reason = h.Reason,
                    ChangedByUserId = h.ChangedByUserId,
                    ChangedByUsername = h.ChangedByUser != null ? h.ChangedByUser.Username : "Hệ thống",
                    CreatedAtUtc = h.CreatedAtUtc
                })
                .ToListAsync();
        }

        private async Task<List<LeaveBalanceDto>> BuildBalanceDtosAsync(
            int year, int? employeeId, int? departmentId, string? staffGroup, string? searchTerm)
        {
            var query = _db.LeaveBalances
                .AsNoTracking()
                .Include(b => b.Employee).ThenInclude(e => e!.Department)
                .Where(b => b.Year == year);

            if (employeeId.HasValue)
                query = query.Where(b => b.EmployeeId == employeeId.Value);

            if (departmentId.HasValue)
                query = query.Where(b => b.Employee != null && b.Employee.DepartmentId == departmentId.Value);

            if (!string.IsNullOrWhiteSpace(staffGroup))
                query = query.Where(b => b.Employee != null && b.Employee.StaffGroup == staffGroup.Trim());

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim().ToLower();
                query = query.Where(b => b.Employee != null && b.Employee.FullName.ToLower().Contains(term));
            }

            var balances = await query.OrderBy(b => b.Employee!.FullName).ToListAsync();
            var empIds = balances.Select(b => b.EmployeeId).ToList();

            var yearStart = new DateTime(year, 1, 1);
            var yearEnd = new DateTime(year, 12, 31);

            var requests = await _db.LeaveRequests
                .AsNoTracking()
                .Include(r => r.LeaveType)
                .Where(r => empIds.Contains(r.EmployeeId) && r.StartDate <= yearEnd && r.EndDate >= yearStart)
                .ToListAsync();

            return balances.Select(b =>
            {
                var pendingAnnual = requests
                    .Where(r => r.EmployeeId == b.EmployeeId &&
                                r.Status == "Pending" &&
                                (r.LeaveType == null || r.LeaveType.DeductsAnnualQuota) &&
                                r.StartDate.Year == year)
                    .Sum(r => r.CalculatedDays);

                var unpaidUsed = requests
                    .Where(r => r.EmployeeId == b.EmployeeId &&
                                r.Status == "Approved" &&
                                r.LeaveType != null &&
                                r.LeaveType.Code == "Unpaid" &&
                                r.StartDate.Year == year)
                    .Sum(r => r.CalculatedDays);

                var totalEntitled = b.BaseEntitledDays + b.SeniorityDays + b.CarriedOverDays + b.AdjustedDays;
                var remaining = totalEntitled - b.UsedDays;

                return new LeaveBalanceDto
                {
                    Id = b.Id,
                    EmployeeId = b.EmployeeId,
                    EmployeeName = b.Employee?.FullName ?? "",
                    StaffGroup = b.Employee?.StaffGroup ?? "",
                    DepartmentName = b.Employee?.Department?.Name,
                    HireDate = b.Employee?.HireDate ?? default,
                    Year = b.Year,
                    BaseEntitledDays = b.BaseEntitledDays,
                    SeniorityDays = b.SeniorityDays,
                    CarriedOverDays = b.CarriedOverDays,
                    AdjustedDays = b.AdjustedDays,
                    TotalEntitledDays = totalEntitled,
                    UsedDays = b.UsedDays,
                    PendingAnnualDays = pendingAnnual,
                    RemainingDays = remaining,
                    AvailableAfterPendingDays = remaining - pendingAnnual,
                    UnpaidUsedDays = unpaidUsed
                };
            }).ToList();
        }

        /// <summary>
        /// Tính phép năm theo Bộ luật Lao động 2019 (Điều 113, 114):
        /// - Nhân viên làm đủ năm: BaseAnnualDays (mặc định 12 ngày).
        /// - Nhân viên mới vào trong năm: tỷ lệ theo số tháng làm việc trong năm.
        /// - Thâm niên: cứ đủ SeniorityStepYears (5 năm) tại đơn vị được cộng thêm SeniorityBonusDays (1 ngày).
        /// </summary>
        public static (decimal BaseDays, decimal SeniorityDays) CalculateEntitlement(
            DateTime hireDate, int year, LeavePolicyConfig policy)
        {
            var yearStart = new DateTime(year, 1, 1);
            var yearEnd = new DateTime(year, 12, 31);

            if (hireDate.Date > yearEnd)
                return (0m, 0m);

            decimal baseDays = policy.BaseAnnualDays;
            if (policy.ProrateNewHires && hireDate.Year == year)
            {
                // Nếu vào làm từ ngày 1..15 thì tính cả tháng đó, từ ngày 16 trở đi tính từ tháng sau
                int startMonth = hireDate.Day <= 15 ? hireDate.Month : hireDate.Month + 1;
                int monthsWorked = Math.Max(0, 13 - startMonth);
                baseDays = Math.Floor(policy.BaseAnnualDays * monthsWorked / 12m);
            }

            // Tính số năm làm việc đủ tại thời điểm cuối năm
            int fullYears = year - hireDate.Year;
            if (hireDate.Month > 12 || (hireDate.Month == 12 && hireDate.Day > 31))
                fullYears--;
            if (year == hireDate.Year) fullYears = 0;

            decimal seniorityDays = 0m;
            if (policy.SeniorityStepYears > 0 && fullYears >= policy.SeniorityStepYears)
            {
                seniorityDays = (fullYears / policy.SeniorityStepYears) * policy.SeniorityBonusDays;
            }

            return (baseDays, seniorityDays);
        }

        private static void ValidateYear(int year)
        {
            if (year < 2000 || year > 2100)
                throw new BadRequestException("Năm không hợp lệ.");
        }
    }
}

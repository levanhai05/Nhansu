using Microsoft.EntityFrameworkCore;
using QLNhanSu.Data;
using QLNhanSu.DTOs;
using QLNhanSu.DTOs.Common;
using QLNhanSu.Exceptions;
using QLNhanSu.Models;
using QLNhanSu.Repositories;

namespace QLNhanSu.Services
{
    public class EmployeeService : IEmployeeService
    {
        private readonly IEmployeeRepository _repo;
        private readonly AppDbContext _db;

        public EmployeeService(IEmployeeRepository repo, AppDbContext db)
        {
            _repo = repo;
            _db = db;
        }

        public async Task<PagedResult<EmployeeDto>> GetAllAsync(EmployeeQueryParameters queryParams)
        {
            var paged = await _repo.GetPagedAsync(queryParams);

            return new PagedResult<EmployeeDto>(
                paged.Items.Select(ToDto).ToList(),
                paged.TotalCount,
                paged.PageNumber,
                paged.PageSize);
        }

        public async Task<EmployeeDto> GetByIdAsync(int id)
        {
            var employee = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy nhân viên có Id = {id}.");
            return ToDto(employee);
        }

        public async Task<EmployeeDto> CreateAsync(EmployeeCreateDto dto)
        {
            await ValidateReferencesAsync(dto);
            var staffGroup = await ResolveStaffGroupAsync(dto.StaffGroup, dto.PositionId);

            var employee = new Employee
            {
                FullName = dto.FullName,
                DateOfBirth = dto.DateOfBirth,
                Gender = dto.Gender,
                Email = dto.Email,
                Phone = dto.Phone,
                Address = dto.Address,
                HireDate = dto.HireDate,
                DepartmentId = dto.DepartmentId,
                PositionId = dto.PositionId,
                StaffGroup = staffGroup,
                IsActive = true
            };

            await _repo.AddAsync(employee);
            await _repo.SaveChangesAsync();

            var created = await _repo.GetByIdAsync(employee.Id);
            return ToDto(created!);
        }

        public async Task UpdateAsync(int id, EmployeeCreateDto dto)
        {
            var employee = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy nhân viên có Id = {id}.");

            await ValidateReferencesAsync(dto);
            var staffGroup = string.IsNullOrWhiteSpace(dto.StaffGroup)
                ? employee.StaffGroup
                : dto.StaffGroup.Trim();

            employee.FullName = dto.FullName;
            employee.DateOfBirth = dto.DateOfBirth;
            employee.Gender = dto.Gender;
            employee.Email = dto.Email;
            employee.Phone = dto.Phone;
            employee.Address = dto.Address;
            employee.HireDate = dto.HireDate;
            employee.DepartmentId = dto.DepartmentId;
            employee.PositionId = dto.PositionId;
            employee.StaffGroup = staffGroup;

            await _repo.SaveChangesAsync();
        }

        public async Task DeactivateAsync(int id)
        {
            var employee = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy nhân viên có Id = {id}.");

            employee.IsActive = false;
            await _repo.SaveChangesAsync();
        }

        private async Task<string> ResolveStaffGroupAsync(string? requested, int positionId)
        {
            if (!string.IsNullOrWhiteSpace(requested))
                return requested.Trim();

            var posName = await _db.Positions.AsNoTracking()
                .Where(p => p.Id == positionId)
                .Select(p => p.Name)
                .FirstOrDefaultAsync() ?? "";

            if (posName.Contains("Giảng viên", StringComparison.OrdinalIgnoreCase) ||
                posName.Contains("Trợ giảng", StringComparison.OrdinalIgnoreCase))
            {
                return "Lecturer";
            }

            return "SupportStaff";
        }

        private async Task ValidateReferencesAsync(EmployeeCreateDto dto)
        {
            var today = VietnamTimeHelper.Today;
            if (dto.DateOfBirth == default || dto.HireDate == default)
                throw new BadRequestException("Ngày sinh và ngày vào làm là bắt buộc.");

            if (dto.DateOfBirth.Date >= today)
                throw new BadRequestException("Ngày sinh phải trước ngày hiện tại.");

            if (dto.HireDate.Date <= dto.DateOfBirth.Date)
                throw new BadRequestException("Ngày vào làm phải sau ngày sinh.");

            if (dto.HireDate.Date > today)
                throw new BadRequestException("Ngày vào làm không được ở tương lai.");

            if (!await _repo.DepartmentExistsAsync(dto.DepartmentId))
                throw new BadRequestException("DepartmentId không tồn tại.");

            if (!await _repo.PositionExistsAsync(dto.PositionId))
                throw new BadRequestException("PositionId không tồn tại.");
        }

        private static EmployeeDto ToDto(Employee e) => new()
        {
            Id = e.Id,
            FullName = e.FullName,
            DateOfBirth = e.DateOfBirth,
            Gender = e.Gender,
            Email = e.Email,
            Phone = e.Phone,
            Address = e.Address,
            HireDate = e.HireDate,
            IsActive = e.IsActive,
            DepartmentId = e.DepartmentId,
            DepartmentName = e.Department?.Name,
            PositionId = e.PositionId,
            PositionName = e.Position?.Name,
            StaffGroup = e.StaffGroup
        };
    }
}
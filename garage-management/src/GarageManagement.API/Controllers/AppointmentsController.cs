using GarageManagement.Application.Interfaces;
using GarageManagement.Domain.Entities;
using GarageManagement.Domain.Enums;
using GarageManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageManagement.API.Controllers;

[ApiController]
[Route("api/v1/appointments")]
[Authorize]
public class AppointmentsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public AppointmentsController(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    // GET /api/v1/appointments/slots - BranchManager: list slots
    [HttpGet("slots")]
    public async Task<IActionResult> GetSlots([FromQuery] Guid? branchId)
    {
        var query = _db.AppointmentSlots.AsQueryable();
        if (branchId.HasValue)
            query = query.Where(s => s.BranchId == branchId.Value);
        else if (_tenantContext.BranchId.HasValue)
            query = query.Where(s => s.BranchId == _tenantContext.BranchId.Value);

        var slots = await query.Select(s => new
        {
            s.Id,
            s.BranchId,
            s.DayOfWeek,
            s.StartTime,
            s.EndTime,
            s.MaxConcurrent
        }).ToListAsync();

        return Ok(slots);
    }

    // POST /api/v1/appointments/slots - BranchManager: create slot
    [HttpPost("slots")]
    public async Task<IActionResult> CreateSlot([FromBody] CreateSlotRequest request)
    {
        var slot = new AppointmentSlot
        {
            TenantId = _tenantContext.TenantId,
            BranchId = request.BranchId,
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            MaxConcurrent = request.MaxConcurrent
        };
        _db.AppointmentSlots.Add(slot);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetSlots), new { id = slot.Id }, slot);
    }

    // PUT /api/v1/appointments/slots/{id}
    [HttpPut("slots/{id}")]
    public async Task<IActionResult> UpdateSlot(Guid id, [FromBody] CreateSlotRequest request)
    {
        var slot = await _db.AppointmentSlots.FindAsync(id);
        if (slot == null) return NotFound();

        slot.DayOfWeek = request.DayOfWeek;
        slot.StartTime = request.StartTime;
        slot.EndTime = request.EndTime;
        slot.MaxConcurrent = request.MaxConcurrent;
        await _db.SaveChangesAsync();
        return Ok(slot);
    }

    // DELETE /api/v1/appointments/slots/{id}
    [HttpDelete("slots/{id}")]
    public async Task<IActionResult> DeleteSlot(Guid id)
    {
        var slot = await _db.AppointmentSlots.FindAsync(id);
        if (slot == null) return NotFound();
        _db.AppointmentSlots.Remove(slot);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // GET /api/v1/appointments/available-slots?branch_id=&date=
    [HttpGet("available-slots")]
    public async Task<IActionResult> GetAvailableSlots([FromQuery] Guid branchId, [FromQuery] DateTime date)
    {
        if (date.Date < DateTime.UtcNow.Date)
            return BadRequest(new { error = "Cannot book appointments in the past." });

        var dayOfWeek = date.DayOfWeek;
        var slots = await _db.AppointmentSlots
            .Where(s => s.BranchId == branchId && s.DayOfWeek == dayOfWeek)
            .ToListAsync();

        var bookedCount = await _db.Appointments
            .Where(a => a.BranchId == branchId
                && a.ScheduledDate.Date == date.Date
                && a.Status != AppointmentStatus.Cancelled)
            .GroupBy(a => a.ScheduledTime)
            .Select(g => new { Time = g.Key, Count = g.Count() })
            .ToListAsync();

        var result = slots.Select(slot => new
        {
            slot.Id,
            slot.StartTime,
            slot.EndTime,
            slot.MaxConcurrent,
            BookedCount = bookedCount.FirstOrDefault(b => b.Time == slot.StartTime)?.Count ?? 0,
            Available = (bookedCount.FirstOrDefault(b => b.Time == slot.StartTime)?.Count ?? 0) < slot.MaxConcurrent
        });

        return Ok(result);
    }

    // POST /api/v1/appointments - customer books
    [HttpPost]
    public async Task<IActionResult> BookAppointment([FromBody] BookAppointmentRequest request)
    {
        if (request.ScheduledDate.Date < DateTime.UtcNow.Date)
            return BadRequest(new { error = "Cannot book appointments in the past." });

        // Check capacity
        var slot = await _db.AppointmentSlots
            .FirstOrDefaultAsync(s => s.BranchId == request.BranchId
                && s.DayOfWeek == request.ScheduledDate.DayOfWeek
                && s.StartTime == request.ScheduledTime);

        if (slot == null)
            return BadRequest(new { error = "No slot available for this time." });

        var bookedCount = await _db.Appointments
            .CountAsync(a => a.BranchId == request.BranchId
                && a.ScheduledDate.Date == request.ScheduledDate.Date
                && a.ScheduledTime == request.ScheduledTime
                && a.Status != AppointmentStatus.Cancelled);

        if (bookedCount >= slot.MaxConcurrent)
            return Conflict(new { error = "This time slot is fully booked." });

        var appointment = new Appointment
        {
            TenantId = _tenantContext.TenantId,
            BranchId = request.BranchId,
            CustomerId = request.CustomerId,
            VehicleId = request.VehicleId,
            ServiceType = request.ServiceType,
            ScheduledDate = request.ScheduledDate.Date,
            ScheduledTime = request.ScheduledTime,
            DurationMinutes = request.DurationMinutes,
            Notes = request.Notes,
            Status = AppointmentStatus.Pending
        };

        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetAppointment), new { id = appointment.Id }, new { appointment.Id, appointment.Status });
    }

    // GET /api/v1/appointments
    [HttpGet]
    public async Task<IActionResult> GetAppointments([FromQuery] AppointmentStatus? status, [FromQuery] Guid? branchId, [FromQuery] DateTime? date)
    {
        var query = _db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.Vehicle)
            .AsQueryable();

        if (status.HasValue) query = query.Where(a => a.Status == status.Value);
        if (branchId.HasValue) query = query.Where(a => a.BranchId == branchId.Value);
        else if (_tenantContext.BranchId.HasValue) query = query.Where(a => a.BranchId == _tenantContext.BranchId.Value);
        if (date.HasValue) query = query.Where(a => a.ScheduledDate.Date == date.Value.Date);

        var appointments = await query
            .OrderBy(a => a.ScheduledDate)
            .ThenBy(a => a.ScheduledTime)
            .Select(a => new
            {
                a.Id,
                a.Status,
                a.ScheduledDate,
                a.ScheduledTime,
                a.ServiceType,
                a.DurationMinutes,
                a.Notes,
                a.RepairOrderId,
                Customer = new { a.Customer.FullName, a.Customer.Phone },
                Vehicle = new { a.Vehicle.PlateNumber, a.Vehicle.Make, a.Vehicle.Model }
            })
            .ToListAsync();

        return Ok(appointments);
    }

    // GET /api/v1/appointments/{id}
    [HttpGet("{id}")]
    public async Task<IActionResult> GetAppointment(Guid id)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.Vehicle)
            .Include(a => a.Branch)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null) return NotFound();
        return Ok(appointment);
    }

    // POST /api/v1/appointments/{id}/confirm
    [HttpPost("{id}/confirm")]
    public async Task<IActionResult> Confirm(Guid id)
    {
        var appointment = await _db.Appointments.FindAsync(id);
        if (appointment == null) return NotFound();
        appointment.Status = AppointmentStatus.Confirmed;
        await _db.SaveChangesAsync();
        return Ok(new { appointment.Id, appointment.Status });
    }

    // POST /api/v1/appointments/{id}/cancel
    [HttpPost("{id}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var appointment = await _db.Appointments.FindAsync(id);
        if (appointment == null) return NotFound();
        appointment.Status = AppointmentStatus.Cancelled;
        await _db.SaveChangesAsync();
        return Ok(new { appointment.Id, appointment.Status });
    }

    // POST /api/v1/appointments/{id}/reschedule
    [HttpPost("{id}/reschedule")]
    public async Task<IActionResult> Reschedule(Guid id, [FromBody] RescheduleRequest request)
    {
        if (request.NewDate.Date < DateTime.UtcNow.Date)
            return BadRequest(new { error = "Cannot reschedule to a past date." });

        var appointment = await _db.Appointments.FindAsync(id);
        if (appointment == null) return NotFound();

        appointment.ScheduledDate = request.NewDate.Date;
        appointment.ScheduledTime = request.NewTime;
        appointment.Status = AppointmentStatus.Pending;
        await _db.SaveChangesAsync();
        return Ok(new { appointment.Id, appointment.Status });
    }

    // POST /api/v1/appointments/{id}/check-in - creates repair order
    [HttpPost("{id}/check-in")]
    public async Task<IActionResult> CheckIn(Guid id)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.Vehicle)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null) return NotFound();
        if (appointment.Status == AppointmentStatus.Cancelled)
            return BadRequest(new { error = "Cannot check in a cancelled appointment." });

        // Create repair order
        var repairOrder = new RepairOrder
        {
            TenantId = appointment.TenantId,
            BranchId = appointment.BranchId,
            CustomerId = appointment.CustomerId,
            VehicleId = appointment.VehicleId,
            AppointmentId = appointment.Id,
            Notes = $"Created from appointment. Service: {appointment.ServiceType}",
            Status = RepairOrderStatus.Received,
            ReceivedAt = DateTime.UtcNow
        };

        _db.RepairOrders.Add(repairOrder);
        appointment.Status = AppointmentStatus.CheckedIn;
        appointment.RepairOrderId = repairOrder.Id;
        await _db.SaveChangesAsync();

        return Ok(new { appointment.Id, RepairOrderId = repairOrder.Id, appointment.Status });
    }
}

public record CreateSlotRequest(Guid BranchId, DayOfWeek DayOfWeek, TimeSpan StartTime, TimeSpan EndTime, int MaxConcurrent);
public record BookAppointmentRequest(Guid BranchId, Guid CustomerId, Guid VehicleId, string ServiceType, DateTime ScheduledDate, TimeSpan ScheduledTime, int DurationMinutes, string? Notes);
public record RescheduleRequest(DateTime NewDate, TimeSpan NewTime);

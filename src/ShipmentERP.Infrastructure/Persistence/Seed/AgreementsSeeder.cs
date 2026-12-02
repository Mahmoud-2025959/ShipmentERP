using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Attendance;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Organization;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Infrastructure.Persistence.Seed;

/// <summary>
/// Contracts, recent attendance and customer interactions, created through the domain model. Runs once (when no vendor
/// contract exists), so databases seeded before these modules existed get them too.
/// </summary>
public sealed class AgreementsSeeder
{
    private const int RandomSeed = 7;
    private const int AttendanceDays = 14;
    private const int ContractYears = 1;
    private const int VendorPaymentTermsDays = 30;
    private const int LateEvery = 6;
    private const int AbsentEvery = 17;
    private const int ShiftHours = 8;
    private const int LateMinutes = 40;
    private const decimal MinimumCharge = 1_500m;
    private const decimal DeltaDiscount = 0.05m;
    private const decimal RedSeaDiscount = 0.03m;
    private const int FirstMonth = 1;
    private const int FirstDay = 1;

    private static readonly (string Origin, string Destination, decimal RatePerKg, int TransitDays)[] FastLaneRates =
    {
        ("Cairo", "Alexandria", 2.6m, 1), ("Cairo", "Hurghada", 4.9m, 2), ("Alexandria", "Cairo", 2.7m, 1), ("Cairo", "Aswan", 5.9m, 3)
    };

    private static readonly (string Origin, string Destination, decimal RatePerKg, int TransitDays)[] SinaiRates =
    {
        ("Cairo", "Suez", 2.9m, 1), ("Ismailia", "Port Said", 2.4m, 1), ("Cairo", "Ismailia", 2.8m, 1), ("Ismailia", "Cairo", 2.8m, 1)
    };

    private readonly AppDbContext _db;
    private readonly IWorkSchedule _schedule;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AgreementsSeeder> _logger;

    public AgreementsSeeder(AppDbContext db, IWorkSchedule schedule, TimeProvider timeProvider, ILogger<AgreementsSeeder> logger)
    {
        _db = db;
        _schedule = schedule;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken ct)
    {
        if (await _db.VendorContracts.AnyAsync(ct))
            return;

        var currency = await _db.Companies.Select(c => c.BaseCurrency).FirstOrDefaultAsync(ct);
        var vendors = await _db.Vendors.ToDictionaryAsync(v => v.Code, ct);
        var customers = await _db.Customers.Include(c => c.Contacts).ToDictionaryAsync(c => c.Code, ct);
        if (currency is null || !vendors.ContainsKey(SeedCodes.FastLaneCarrier) || !vendors.ContainsKey(SeedCodes.SinaiCarrier) || customers.Count == 0)
            return;

        _logger.LogInformation("Seeding contracts, attendance and customer interactions");
        var today = _timeProvider.UtcToday();
        var start = new DateOnly(today.Year, FirstMonth, FirstDay);
        var end = start.AddYears(ContractYears).AddDays(-1);

        SignVendorContract(SeedCodes.FastLaneContract, vendors[SeedCodes.FastLaneCarrier], start, end, currency, FastLaneRates);
        SignVendorContract(SeedCodes.SinaiContract, vendors[SeedCodes.SinaiCarrier], start, end, currency, SinaiRates);

        if (customers.TryGetValue(SeedCodes.DeltaCustomer, out var delta))
        {
            _db.CustomerContracts.Add(CustomerContract.Sign(SeedCodes.DeltaContract, delta, start, end, DeltaDiscount, SeedTexts.VolumeDiscountTerms));
            LogInteractions(delta, today);
        }
        if (customers.TryGetValue(SeedCodes.RedSeaCustomer, out var redSea))
            _db.CustomerContracts.Add(CustomerContract.Sign(SeedCodes.RedSeaContract, redSea, start, end, RedSeaDiscount, SeedTexts.ColdChainTerms));

        await SeedAttendanceAsync(today, ct);
        await _db.SaveChangesAsync(ct);
    }

    private void SignVendorContract(
        string number, Vendor vendor, DateOnly start, DateOnly end, string currency,
        IEnumerable<(string Origin, string Destination, decimal RatePerKg, int TransitDays)> rates)
    {
        var contract = VendorContract.Sign(number, vendor, start, end, VendorPaymentTermsDays, currency);
        foreach (var rate in rates)
            contract.AddRate(rate.Origin, rate.Destination, rate.RatePerKg, MinimumCharge, rate.TransitDays);
        _db.VendorContracts.Add(contract);
    }

    private void LogInteractions(Customer customer, DateOnly today)
    {
        var contactId = customer.Contacts.Select(c => (Guid?)c.Id).FirstOrDefault();
        _db.CustomerInteractions.Add(CustomerInteraction.Log(customer, contactId, InteractionChannel.Meeting, InteractionDirection.Outbound,
            SeedTexts.QuarterlyReview, SeedTexts.QuarterlyReviewNotes, At(today.AddDays(-20), ShiftHours + 2)));
        _db.CustomerInteractions.Add(CustomerInteraction.Log(customer, contactId, InteractionChannel.Phone, InteractionDirection.Inbound,
            SeedTexts.DelayEnquiry, null, At(today.AddDays(-6), ShiftHours + 3)));
    }

    /// <summary>Two weeks of attendance for active employees: mostly on time, some late arrivals and a few absences.</summary>
    private async Task SeedAttendanceAsync(DateOnly today, CancellationToken ct)
    {
        var random = new Random(RandomSeed);
        var employees = await _db.Employees.Where(e => e.Status == EmploymentStatus.Active).OrderBy(e => e.EmployeeNumber).ToListAsync(ct);
        var policy = _schedule.Policy;
        var counter = 0;

        for (var day = today.AddDays(-AttendanceDays); day < today; day = day.AddDays(1))
        {
            if (day.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday)   // Egyptian weekend
                continue;

            foreach (var employee in employees)
            {
                counter++;
                if (counter % AbsentEvery == 0)
                {
                    _db.AttendanceRecords.Add(AttendanceRecord.RecordAbsence(employee.Id, day, AttendanceStatus.Absent, SeedTexts.SickDay));
                    continue;
                }

                var lateBy = counter % LateEvery == 0 ? policy.GraceMinutes + LateMinutes : random.Next(policy.GraceMinutes);
                var localCheckIn = policy.ShiftStart.AddMinutes(lateBy);
                var checkInUtc = ToUtc(day, localCheckIn);
                var record = AttendanceRecord.CheckIn(employee, day, checkInUtc, localCheckIn, policy);
                record.CheckOut(checkInUtc.AddHours(ShiftHours));
                _db.AttendanceRecords.Add(record);
            }
        }
    }

    /// <summary>Converts a local working time back to UTC by measuring the schedule's offset for that day.</summary>
    private DateTime ToUtc(DateOnly day, TimeOnly localTime)
    {
        var guess = day.ToDateTime(localTime, DateTimeKind.Utc);
        var offset = _schedule.LocalTime(guess).ToTimeSpan() - localTime.ToTimeSpan();
        return guess - offset;
    }

    private static DateTime At(DateOnly day, int hour) => day.ToDateTime(new TimeOnly(hour, default), DateTimeKind.Utc);
}

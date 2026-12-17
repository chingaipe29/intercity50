using LusakaBusTerminus.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace LusakaBusTerminus.Infrastructure.Persistence.Converters;

// Single-value value objects are stored as one plain string column (so they can be indexed and made unique).
// EF skips the converter for null, so nullable value objects (NrcNumber?, PhoneNumber?) just work.
// Money is the multi-column value object and is mapped as a complex type instead (see PersistenceExtensions in step 2).

public sealed class EmailAddressConverter : ValueConverter<EmailAddress, string>
{
    public EmailAddressConverter() : base(v => v.Value, v => EmailAddress.Create(v)) { }
}

public sealed class PhoneNumberConverter : ValueConverter<PhoneNumber, string>
{
    public PhoneNumberConverter() : base(v => v.Value, v => PhoneNumber.Create(v)) { }
}

public sealed class SeatNumberConverter : ValueConverter<SeatNumber, string>
{
    public SeatNumberConverter() : base(v => v.Value, v => SeatNumber.Create(v)) { }
}

public sealed class BookingReferenceConverter : ValueConverter<BookingReference, string>
{
    public BookingReferenceConverter() : base(v => v.Value, v => BookingReference.Create(v)) { }
}

public sealed class TrackingNumberConverter : ValueConverter<TrackingNumber, string>
{
    public TrackingNumberConverter() : base(v => v.Value, v => TrackingNumber.Create(v)) { }
}

public sealed class NrcNumberConverter : ValueConverter<NrcNumber, string>
{
    public NrcNumberConverter() : base(v => v.Value, v => NrcNumber.Create(v)) { }
}

public sealed class PlateNumberConverter : ValueConverter<PlateNumber, string>
{
    public PlateNumberConverter() : base(v => v.Value, v => PlateNumber.Create(v)) { }
}

using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace LeaveTrack.Infrastructure.Persistence;

/// <summary>
/// The installed MongoDB.Driver version doesn't ship a built-in DateOnly
/// serializer, so without this, the driver falls back to representing
/// DateOnly as a nested BSON document (its internal fields) — which the
/// driver itself can round-trip, but which turns into garbage once the
/// API serializes it back out to JSON for the frontend. Storing it as a
/// plain "yyyy-MM-dd" string avoids that entirely and matches the format
/// HTML date inputs and DateOnly.Parse already agree on.
/// </summary>
public sealed class DateOnlyStringSerializer : SerializerBase<DateOnly>
{
    private const string Format = "yyyy-MM-dd";

    public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, DateOnly value)
    {
        context.Writer.WriteString(value.ToString(Format));
    }

    public override DateOnly Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        var text = context.Reader.ReadString();
        return DateOnly.ParseExact(text, Format);
    }
}

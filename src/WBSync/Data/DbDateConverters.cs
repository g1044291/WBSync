using System.Globalization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace WBSync.Data;

/// <summary><see cref="DateOnly"/> と DB 保存形式（<c>yyyy-MM-dd</c> の文字列）を相互変換する値コンバーター。</summary>
/// <remarks>読み込み時は <c>yyyy/MM/dd</c> など他の形式も許容し、書き込み時は <c>yyyy-MM-dd</c> に揃える。</remarks>
internal sealed class DbDateOnlyConverter : ValueConverter<DateOnly, string>
{
    /// <summary>DB に保存する日付の書式。</summary>
    internal const string Format = "yyyy-MM-dd";

    /// <summary>コンバーターを生成する。</summary>
    public DbDateOnlyConverter()
        : base(
            v => v.ToString(Format, CultureInfo.InvariantCulture),
            v => DateOnly.Parse(v, CultureInfo.InvariantCulture))
    {
    }
}

/// <summary><see cref="DateTime"/> と DB 保存形式（<c>yyyy-MM-dd HH:mm:ss</c> の文字列）を相互変換する値コンバーター。</summary>
/// <remarks>読み込み時は秒未満付きなど他の形式も許容し、書き込み時は秒単位に揃える。</remarks>
internal sealed class DbDateTimeConverter : ValueConverter<DateTime, string>
{
    /// <summary>DB に保存する日時の書式。</summary>
    internal const string Format = "yyyy-MM-dd HH:mm:ss";

    /// <summary>コンバーターを生成する。</summary>
    public DbDateTimeConverter()
        : base(
            v => v.ToString(Format, CultureInfo.InvariantCulture),
            v => DateTime.Parse(v, CultureInfo.InvariantCulture))
    {
    }
}

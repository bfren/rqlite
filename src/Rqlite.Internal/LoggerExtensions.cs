// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace Rqlite.Internal;

/// <summary>
/// Extension methods for <see cref="ILogger"/> to use <see cref="LoggerMessage"/> pattern.
/// </summary>
public static partial class LoggerExtensions
{
	// Matches every JSON escape, not only \uXXXX, so that in \\u0041, which is an escaped backslash and then text, the
	// second backslash isn't read as the start of another - #150
	// HT https://stackoverflow.com/a/462586/8199362
	[GeneratedRegex(@"\\(?:u([0-9A-Fa-f]{4})|.)")]
	private static partial Regex JsonEscapes();

	// Control characters, line and paragraph separators, and the characters Unicode lists as Bidi_Control. A value with
	// one in could clear a terminal, look like a new line, or show the text after it reversed. Other invisible
	// characters aren't here, because emoji and some languages need them - #147 #149
	[GeneratedRegex(@"[\p{Cc}\p{Zl}\p{Zp}\u061C\u200E\u200F\u202A-\u202E\u2066-\u2069]")]
	private static partial Regex UnsafeCharacters();

	private static readonly Action<ILogger, string, Exception?> LogErr =
		LoggerMessage.Define<string>(LogLevel.Error, new(), "Error: {Failure}");

	private static readonly Action<ILogger, HttpMethod, Uri?, string?, Exception?> LogRequest =
		LoggerMessage.Define<HttpMethod, Uri?, string?>(LogLevel.Debug, new(), "{Method} {Uri}: {Content}");

	private static readonly Action<ILogger, string, Exception?> LogResponseJson =
		LoggerMessage.Define<string>(LogLevel.Debug, new(), "Response JSON: {Json}");

	/// <summary>
	/// Unescape UTF8 characters to show correctly in logs. Characters that change how a log displays, such as control
	/// characters, line separators and those that change text direction, are written as <c>\uXXXX</c>. Escaped quotes
	/// and backslashes stay escaped, so JSON still has the same values.
	/// </summary>
	/// <param name="bytes">UTF8 string as byte array.</param>
	/// <returns>Unescaped string (or empty string if <paramref name="bytes"/> is null or empty).</returns>
	public static string UnescapeUTF8(byte[]? bytes)
	{
		if (bytes is null || bytes.Length == 0)
		{
			return string.Empty;
		}

		return EscapeUnsafe(JsonEscapes().Replace(
			input: Encoding.UTF8.GetString(bytes),
			evaluator: match => match.Groups[1].Success && parse(match) is not ('"' or '\\') and var character
				? character.ToString()
				: match.Value
		));

		static char parse(Match m) =>
			(char)int.Parse(m.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
	}

	/// <summary>
	/// Write each character that changes how a log displays as <c>\uXXXX</c>.
	/// </summary>
	/// <param name="text">Text to log.</param>
	/// <returns>The text, with only those characters changed.</returns>
	private static string EscapeUnsafe(string text) =>
		UnsafeCharacters().Replace(
			input: text,
			evaluator: match => string.Create(CultureInfo.InvariantCulture, $"\\u{(int)match.Value[0]:X4}")
		);

	/// <summary>
	/// Log a Failure. Characters in its message that change how a log displays, such as control characters, line
	/// separators and those that change text direction, are written as <c>\uXXXX</c>.
	/// </summary>
	/// <param name="this">ILogger.</param>
	/// <param name="value">Failure.</param>
	public static void Err(this ILogger @this, Failure value) =>
		// The message can hold text from the server, such as the reason a request was rejected - #153
		LogErr(@this, EscapeUnsafe(value.ToString()), value.Exception);

	/// <summary>
	/// Log a <see cref="HttpRequestMessage"/>.
	/// </summary>
	/// <param name="this">ILogger.</param>
	/// <param name="request">HttpRequestMessage instance.</param>
	public static void Request(this ILogger @this, HttpRequestMessage request)
	{
		// Getting the content ready to log copies the whole body, so only do it if the message will be written - #125
		if (!@this.IsEnabled(LogLevel.Debug))
		{
			return;
		}

		var content = UnescapeUTF8(request.Content?.ReadAsByteArrayAsync().Result);
		LogRequest(@this, request.Method, request.RequestUri, content, null);
	}

	/// <summary>
	/// Log response JSON. Characters that change how a log displays, such as control characters, line separators and
	/// those that change text direction, are written as <c>\uXXXX</c>.
	/// </summary>
	/// <param name="this">ILogger.</param>
	/// <param name="json">Response JSON string.</param>
	public static void ResponseJson(this ILogger @this, string json)
	{
		// Looking for characters to escape reads the whole response, so only do it if the message will be logged - #125
		if (!@this.IsEnabled(LogLevel.Debug))
		{
			return;
		}

		LogResponseJson(@this, EscapeUnsafe(json), null);
	}
}

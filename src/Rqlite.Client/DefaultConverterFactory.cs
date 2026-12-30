// Rqlite: Client for .NET
// Copyright (c) bfren - licensed under https://mit.bfren.dev/2023

using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rqlite.Client;

/// <summary>
/// Uses a default converter for <typeparamref name="T"/>, unless the options have another converter for it.
/// </summary>
/// <typeparam name="T">The type to convert.</typeparam>
/// <param name="defaultConverter">The converter to use when the options have no other.</param>
// System.Text.Json uses the first converter in the list that fits, so if the default were added to the list itself, it
// would win over one that the app adds after it - #123
internal sealed class DefaultConverterFactory<T>(JsonConverter<T> defaultConverter) : JsonConverterFactory
{
	/// <inheritdoc/>
	public override bool CanConvert(Type typeToConvert) =>
		typeToConvert == typeof(T);

	/// <inheritdoc/>
	// skips every factory of this type, not only this one, because two in a list would call each other forever
	public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
		options.Converters.FirstOrNone(
			x => x is not DefaultConverterFactory<T> && x.CanConvert(typeToConvert)
		) switch
		{
			Some<JsonConverter>(JsonConverterFactory factory) =>
				factory.CreateConverter(typeToConvert, options),

			Some<JsonConverter>(var converter) =>
				converter,

			None =>
				defaultConverter
		};
}

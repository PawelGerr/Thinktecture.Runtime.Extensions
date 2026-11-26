namespace Thinktecture;

/// <summary>
/// Marks a type as an ad hoc discriminated union.
/// </summary>
/// <typeparam name="T1">One of the types of the discriminated union.</typeparam>
/// <typeparam name="T2">One of the types of the discriminated union.</typeparam>
/// <remarks>
/// <see cref="AdHocUnionAttribute{T1, T2}"/> has the same settings and is the recommended attribute.
/// </remarks>
/// <seealso cref="AdHocUnionAttribute{T1, T2}">Recommended attribute for ad hoc unions.</seealso>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class UnionAttribute<T1, T2> : UnionAttributeBase
{
   /// <summary>
   /// Changes the name of all members regarding <typeparamref name="T1"/>.
   /// By default, the type name is used.
   /// </summary>
   public string? T1Name { get; set; }

   /// <summary>
   /// Makes the type argument <typeparamref name="T1"/> a nullable reference type.
   /// If <typeparamref name="T1"/> is a struct, the generated code ignores this setting; the property still returns an explicitly assigned value.
   /// </summary>
   /// <remarks>
   /// Returns <c>true</c> when explicitly set to <c>true</c> or when <see cref="T1IsStateless"/> is <c>true</c> and T1 is a reference type (since <c>default(T)</c> for reference types equals <c>null</c>).
   /// </remarks>
   public bool T1IsNullableReferenceType
   {
      get => field || (!typeof(T1).IsValueType && T1IsStateless);
      set;
   }

   /// <summary>
   /// Indicates that <typeparamref name="T1"/> is a stateless type that carries no meaningful instance data.
   /// Stateless types reduce memory footprint by storing only the discriminator index rather than type data.
   /// The generated code will return <c>default(T1)</c> from accessors like <c>AsT1</c> and <c>Value</c>.
   /// It is recommended to use struct types for stateless members to avoid null-handling complexity.
   /// For a reference type, a <see cref="Nullable{T}"/> or a type parameter without a <c>struct</c> constraint, a compilation with C# 15 union support (C# 15 or later and the type <c>System.Runtime.CompilerServices.UnionAttribute</c>) needs <c>SkipCSharpUnion</c> = <c>true</c> (TTRESG086).
   /// </summary>
   public bool T1IsStateless { get; set; }

   /// <summary>
   /// Changes the name of all members regarding <typeparamref name="T2"/>.
   /// By default, the type name is used.
   /// </summary>
   public string? T2Name { get; set; }

   /// <summary>
   /// Makes the type argument <typeparamref name="T2"/> a nullable reference type.
   /// If <typeparamref name="T2"/> is a struct, the generated code ignores this setting; the property still returns an explicitly assigned value.
   /// </summary>
   /// <remarks>
   /// Returns <c>true</c> when explicitly set to <c>true</c> or when <see cref="T2IsStateless"/> is <c>true</c> and T2 is a reference type (since <c>default(T)</c> for reference types equals <c>null</c>).
   /// </remarks>
   public bool T2IsNullableReferenceType
   {
      get => field || (!typeof(T2).IsValueType && T2IsStateless);
      set;
   }

   /// <summary>
   /// Indicates that <typeparamref name="T2"/> is a stateless type that carries no meaningful instance data.
   /// Stateless types reduce memory footprint by storing only the discriminator index rather than type data.
   /// The generated code will return <c>default(T2)</c> from accessors like <c>AsT2</c> and <c>Value</c>.
   /// It is recommended to use struct types for stateless members to avoid null-handling complexity.
   /// For a reference type, a <see cref="Nullable{T}"/> or a type parameter without a <c>struct</c> constraint, a compilation with C# 15 union support (C# 15 or later and the type <c>System.Runtime.CompilerServices.UnionAttribute</c>) needs <c>SkipCSharpUnion</c> = <c>true</c> (TTRESG086).
   /// </summary>
   public bool T2IsStateless { get; set; }
}

/// <summary>
/// Marks a type as an ad hoc discriminated union.
/// </summary>
/// <typeparam name="T1">One of the types of the discriminated union.</typeparam>
/// <typeparam name="T2">One of the types of the discriminated union.</typeparam>
/// <typeparam name="T3">One of the types of the discriminated union.</typeparam>
/// <remarks>
/// <see cref="AdHocUnionAttribute{T1, T2, T3}"/> has the same settings and is the recommended attribute.
/// </remarks>
/// <seealso cref="AdHocUnionAttribute{T1, T2, T3}">Recommended attribute for ad hoc unions.</seealso>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class UnionAttribute<T1, T2, T3> : UnionAttributeBase
{
   /// <summary>
   /// Changes the name of all members regarding <typeparamref name="T1"/>.
   /// By default, the type name is used.
   /// </summary>
   public string? T1Name { get; set; }

   /// <summary>
   /// Makes the type argument <typeparamref name="T1"/> a nullable reference type.
   /// If <typeparamref name="T1"/> is a struct, the generated code ignores this setting; the property still returns an explicitly assigned value.
   /// </summary>
   /// <remarks>
   /// Returns <c>true</c> when explicitly set to <c>true</c> or when <see cref="T1IsStateless"/> is <c>true</c> and T1 is a reference type (since <c>default(T)</c> for reference types equals <c>null</c>).
   /// </remarks>
   public bool T1IsNullableReferenceType
   {
      get => field || (!typeof(T1).IsValueType && T1IsStateless);
      set;
   }

   /// <summary>
   /// Indicates that <typeparamref name="T1"/> is a stateless type that carries no meaningful instance data.
   /// Stateless types reduce memory footprint by storing only the discriminator index rather than type data.
   /// The generated code will return <c>default(T1)</c> from accessors like <c>AsT1</c> and <c>Value</c>.
   /// It is recommended to use struct types for stateless members to avoid null-handling complexity.
   /// For a reference type, a <see cref="Nullable{T}"/> or a type parameter without a <c>struct</c> constraint, a compilation with C# 15 union support (C# 15 or later and the type <c>System.Runtime.CompilerServices.UnionAttribute</c>) needs <c>SkipCSharpUnion</c> = <c>true</c> (TTRESG086).
   /// </summary>
   public bool T1IsStateless { get; set; }

   /// <summary>
   /// Changes the name of all members regarding <typeparamref name="T2"/>.
   /// By default, the type name is used.
   /// </summary>
   public string? T2Name { get; set; }

   /// <summary>
   /// Makes the type argument <typeparamref name="T2"/> a nullable reference type.
   /// If <typeparamref name="T2"/> is a struct, the generated code ignores this setting; the property still returns an explicitly assigned value.
   /// </summary>
   /// <remarks>
   /// Returns <c>true</c> when explicitly set to <c>true</c> or when <see cref="T2IsStateless"/> is <c>true</c> and T2 is a reference type (since <c>default(T)</c> for reference types equals <c>null</c>).
   /// </remarks>
   public bool T2IsNullableReferenceType
   {
      get => field || (!typeof(T2).IsValueType && T2IsStateless);
      set;
   }

   /// <summary>
   /// Indicates that <typeparamref name="T2"/> is a stateless type that carries no meaningful instance data.
   /// Stateless types reduce memory footprint by storing only the discriminator index rather than type data.
   /// The generated code will return <c>default(T2)</c> from accessors like <c>AsT2</c> and <c>Value</c>.
   /// It is recommended to use struct types for stateless members to avoid null-handling complexity.
   /// For a reference type, a <see cref="Nullable{T}"/> or a type parameter without a <c>struct</c> constraint, a compilation with C# 15 union support (C# 15 or later and the type <c>System.Runtime.CompilerServices.UnionAttribute</c>) needs <c>SkipCSharpUnion</c> = <c>true</c> (TTRESG086).
   /// </summary>
   public bool T2IsStateless { get; set; }

   /// <summary>
   /// Changes the name of all members regarding <typeparamref name="T3"/>.
   /// By default, the type name is used.
   /// </summary>
   public string? T3Name { get; set; }

   /// <summary>
   /// Makes the type argument <typeparamref name="T3"/> a nullable reference type.
   /// If <typeparamref name="T3"/> is a struct, the generated code ignores this setting; the property still returns an explicitly assigned value.
   /// </summary>
   /// <remarks>
   /// Returns <c>true</c> when explicitly set to <c>true</c> or when <see cref="T3IsStateless"/> is <c>true</c> and T3 is a reference type (since <c>default(T)</c> for reference types equals <c>null</c>).
   /// </remarks>
   public bool T3IsNullableReferenceType
   {
      get => field || (!typeof(T3).IsValueType && T3IsStateless);
      set;
   }

   /// <summary>
   /// Indicates that <typeparamref name="T3"/> is a stateless type that carries no meaningful instance data.
   /// Stateless types reduce memory footprint by storing only the discriminator index rather than type data.
   /// The generated code will return <c>default(T3)</c> from accessors like <c>AsT3</c> and <c>Value</c>.
   /// It is recommended to use struct types for stateless members to avoid null-handling complexity.
   /// For a reference type, a <see cref="Nullable{T}"/> or a type parameter without a <c>struct</c> constraint, a compilation with C# 15 union support (C# 15 or later and the type <c>System.Runtime.CompilerServices.UnionAttribute</c>) needs <c>SkipCSharpUnion</c> = <c>true</c> (TTRESG086).
   /// </summary>
   public bool T3IsStateless { get; set; }
}

/// <summary>
/// Marks a type as an ad hoc discriminated union.
/// </summary>
/// <typeparam name="T1">One of the types of the discriminated union.</typeparam>
/// <typeparam name="T2">One of the types of the discriminated union.</typeparam>
/// <typeparam name="T3">One of the types of the discriminated union.</typeparam>
/// <typeparam name="T4">One of the types of the discriminated union.</typeparam>
/// <remarks>
/// <see cref="AdHocUnionAttribute{T1, T2, T3, T4}"/> has the same settings and is the recommended attribute.
/// </remarks>
/// <seealso cref="AdHocUnionAttribute{T1, T2, T3, T4}">Recommended attribute for ad hoc unions.</seealso>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class UnionAttribute<T1, T2, T3, T4> : UnionAttributeBase
{
   /// <summary>
   /// Changes the name of all members regarding <typeparamref name="T1"/>.
   /// By default, the type name is used.
   /// </summary>
   public string? T1Name { get; set; }

   /// <summary>
   /// Makes the type argument <typeparamref name="T1"/> a nullable reference type.
   /// If <typeparamref name="T1"/> is a struct, the generated code ignores this setting; the property still returns an explicitly assigned value.
   /// </summary>
   /// <remarks>
   /// Returns <c>true</c> when explicitly set to <c>true</c> or when <see cref="T1IsStateless"/> is <c>true</c> and T1 is a reference type (since <c>default(T)</c> for reference types equals <c>null</c>).
   /// </remarks>
   public bool T1IsNullableReferenceType
   {
      get => field || (!typeof(T1).IsValueType && T1IsStateless);
      set;
   }

   /// <summary>
   /// Indicates that <typeparamref name="T1"/> is a stateless type that carries no meaningful instance data.
   /// Stateless types reduce memory footprint by storing only the discriminator index rather than type data.
   /// The generated code will return <c>default(T1)</c> from accessors like <c>AsT1</c> and <c>Value</c>.
   /// It is recommended to use struct types for stateless members to avoid null-handling complexity.
   /// For a reference type, a <see cref="Nullable{T}"/> or a type parameter without a <c>struct</c> constraint, a compilation with C# 15 union support (C# 15 or later and the type <c>System.Runtime.CompilerServices.UnionAttribute</c>) needs <c>SkipCSharpUnion</c> = <c>true</c> (TTRESG086).
   /// </summary>
   public bool T1IsStateless { get; set; }

   /// <summary>
   /// Changes the name of all members regarding <typeparamref name="T2"/>.
   /// By default, the type name is used.
   /// </summary>
   public string? T2Name { get; set; }

   /// <summary>
   /// Makes the type argument <typeparamref name="T2"/> a nullable reference type.
   /// If <typeparamref name="T2"/> is a struct, the generated code ignores this setting; the property still returns an explicitly assigned value.
   /// </summary>
   /// <remarks>
   /// Returns <c>true</c> when explicitly set to <c>true</c> or when <see cref="T2IsStateless"/> is <c>true</c> and T2 is a reference type (since <c>default(T)</c> for reference types equals <c>null</c>).
   /// </remarks>
   public bool T2IsNullableReferenceType
   {
      get => field || (!typeof(T2).IsValueType && T2IsStateless);
      set;
   }

   /// <summary>
   /// Indicates that <typeparamref name="T2"/> is a stateless type that carries no meaningful instance data.
   /// Stateless types reduce memory footprint by storing only the discriminator index rather than type data.
   /// The generated code will return <c>default(T2)</c> from accessors like <c>AsT2</c> and <c>Value</c>.
   /// It is recommended to use struct types for stateless members to avoid null-handling complexity.
   /// For a reference type, a <see cref="Nullable{T}"/> or a type parameter without a <c>struct</c> constraint, a compilation with C# 15 union support (C# 15 or later and the type <c>System.Runtime.CompilerServices.UnionAttribute</c>) needs <c>SkipCSharpUnion</c> = <c>true</c> (TTRESG086).
   /// </summary>
   public bool T2IsStateless { get; set; }

   /// <summary>
   /// Changes the name of all members regarding <typeparamref name="T3"/>.
   /// By default, the type name is used.
   /// </summary>
   public string? T3Name { get; set; }

   /// <summary>
   /// Makes the type argument <typeparamref name="T3"/> a nullable reference type.
   /// If <typeparamref name="T3"/> is a struct, the generated code ignores this setting; the property still returns an explicitly assigned value.
   /// </summary>
   /// <remarks>
   /// Returns <c>true</c> when explicitly set to <c>true</c> or when <see cref="T3IsStateless"/> is <c>true</c> and T3 is a reference type (since <c>default(T)</c> for reference types equals <c>null</c>).
   /// </remarks>
   public bool T3IsNullableReferenceType
   {
      get => field || (!typeof(T3).IsValueType && T3IsStateless);
      set;
   }

   /// <summary>
   /// Indicates that <typeparamref name="T3"/> is a stateless type that carries no meaningful instance data.
   /// Stateless types reduce memory footprint by storing only the discriminator index rather than type data.
   /// The generated code will return <c>default(T3)</c> from accessors like <c>AsT3</c> and <c>Value</c>.
   /// It is recommended to use struct types for stateless members to avoid null-handling complexity.
   /// For a reference type, a <see cref="Nullable{T}"/> or a type parameter without a <c>struct</c> constraint, a compilation with C# 15 union support (C# 15 or later and the type <c>System.Runtime.CompilerServices.UnionAttribute</c>) needs <c>SkipCSharpUnion</c> = <c>true</c> (TTRESG086).
   /// </summary>
   public bool T3IsStateless { get; set; }

   /// <summary>
   /// Changes the name of all members regarding <typeparamref name="T4"/>.
   /// By default, the type name is used.
   /// </summary>
   public string? T4Name { get; set; }

   /// <summary>
   /// Makes the type argument <typeparamref name="T4"/> a nullable reference type.
   /// If <typeparamref name="T4"/> is a struct, the generated code ignores this setting; the property still returns an explicitly assigned value.
   /// </summary>
   /// <remarks>
   /// Returns <c>true</c> when explicitly set to <c>true</c> or when <see cref="T4IsStateless"/> is <c>true</c> and T4 is a reference type (since <c>default(T)</c> for reference types equals <c>null</c>).
   /// </remarks>
   public bool T4IsNullableReferenceType
   {
      get => field || (!typeof(T4).IsValueType && T4IsStateless);
      set;
   }

   /// <summary>
   /// Indicates that <typeparamref name="T4"/> is a stateless type that carries no meaningful instance data.
   /// Stateless types reduce memory footprint by storing only the discriminator index rather than type data.
   /// The generated code will return <c>default(T4)</c> from accessors like <c>AsT4</c> and <c>Value</c>.
   /// It is recommended to use struct types for stateless members to avoid null-handling complexity.
   /// For a reference type, a <see cref="Nullable{T}"/> or a type parameter without a <c>struct</c> constraint, a compilation with C# 15 union support (C# 15 or later and the type <c>System.Runtime.CompilerServices.UnionAttribute</c>) needs <c>SkipCSharpUnion</c> = <c>true</c> (TTRESG086).
   /// </summary>
   public bool T4IsStateless { get; set; }
}

/// <summary>
/// Marks a type as an ad hoc discriminated union.
/// </summary>
/// <typeparam name="T1">One of the types of the discriminated union.</typeparam>
/// <typeparam name="T2">One of the types of the discriminated union.</typeparam>
/// <typeparam name="T3">One of the types of the discriminated union.</typeparam>
/// <typeparam name="T4">One of the types of the discriminated union.</typeparam>
/// <typeparam name="T5">One of the types of the discriminated union.</typeparam>
/// <remarks>
/// <see cref="AdHocUnionAttribute{T1, T2, T3, T4, T5}"/> has the same settings and is the recommended attribute.
/// </remarks>
/// <seealso cref="AdHocUnionAttribute{T1, T2, T3, T4, T5}">Recommended attribute for ad hoc unions.</seealso>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class UnionAttribute<T1, T2, T3, T4, T5> : UnionAttributeBase
{
   /// <summary>
   /// Changes the name of all members regarding <typeparamref name="T1"/>.
   /// By default, the type name is used.
   /// </summary>
   public string? T1Name { get; set; }

   /// <summary>
   /// Makes the type argument <typeparamref name="T1"/> a nullable reference type.
   /// If <typeparamref name="T1"/> is a struct, the generated code ignores this setting; the property still returns an explicitly assigned value.
   /// </summary>
   /// <remarks>
   /// Returns <c>true</c> when explicitly set to <c>true</c> or when <see cref="T1IsStateless"/> is <c>true</c> and T1 is a reference type (since <c>default(T)</c> for reference types equals <c>null</c>).
   /// </remarks>
   public bool T1IsNullableReferenceType
   {
      get => field || (!typeof(T1).IsValueType && T1IsStateless);
      set;
   }

   /// <summary>
   /// Indicates that <typeparamref name="T1"/> is a stateless type that carries no meaningful instance data.
   /// Stateless types reduce memory footprint by storing only the discriminator index rather than type data.
   /// The generated code will return <c>default(T1)</c> from accessors like <c>AsT1</c> and <c>Value</c>.
   /// It is recommended to use struct types for stateless members to avoid null-handling complexity.
   /// For a reference type, a <see cref="Nullable{T}"/> or a type parameter without a <c>struct</c> constraint, a compilation with C# 15 union support (C# 15 or later and the type <c>System.Runtime.CompilerServices.UnionAttribute</c>) needs <c>SkipCSharpUnion</c> = <c>true</c> (TTRESG086).
   /// </summary>
   public bool T1IsStateless { get; set; }

   /// <summary>
   /// Changes the name of all members regarding <typeparamref name="T2"/>.
   /// By default, the type name is used.
   /// </summary>
   public string? T2Name { get; set; }

   /// <summary>
   /// Makes the type argument <typeparamref name="T2"/> a nullable reference type.
   /// If <typeparamref name="T2"/> is a struct, the generated code ignores this setting; the property still returns an explicitly assigned value.
   /// </summary>
   /// <remarks>
   /// Returns <c>true</c> when explicitly set to <c>true</c> or when <see cref="T2IsStateless"/> is <c>true</c> and T2 is a reference type (since <c>default(T)</c> for reference types equals <c>null</c>).
   /// </remarks>
   public bool T2IsNullableReferenceType
   {
      get => field || (!typeof(T2).IsValueType && T2IsStateless);
      set;
   }

   /// <summary>
   /// Indicates that <typeparamref name="T2"/> is a stateless type that carries no meaningful instance data.
   /// Stateless types reduce memory footprint by storing only the discriminator index rather than type data.
   /// The generated code will return <c>default(T2)</c> from accessors like <c>AsT2</c> and <c>Value</c>.
   /// It is recommended to use struct types for stateless members to avoid null-handling complexity.
   /// For a reference type, a <see cref="Nullable{T}"/> or a type parameter without a <c>struct</c> constraint, a compilation with C# 15 union support (C# 15 or later and the type <c>System.Runtime.CompilerServices.UnionAttribute</c>) needs <c>SkipCSharpUnion</c> = <c>true</c> (TTRESG086).
   /// </summary>
   public bool T2IsStateless { get; set; }

   /// <summary>
   /// Changes the name of all members regarding <typeparamref name="T3"/>.
   /// By default, the type name is used.
   /// </summary>
   public string? T3Name { get; set; }

   /// <summary>
   /// Makes the type argument <typeparamref name="T3"/> a nullable reference type.
   /// If <typeparamref name="T3"/> is a struct, the generated code ignores this setting; the property still returns an explicitly assigned value.
   /// </summary>
   /// <remarks>
   /// Returns <c>true</c> when explicitly set to <c>true</c> or when <see cref="T3IsStateless"/> is <c>true</c> and T3 is a reference type (since <c>default(T)</c> for reference types equals <c>null</c>).
   /// </remarks>
   public bool T3IsNullableReferenceType
   {
      get => field || (!typeof(T3).IsValueType && T3IsStateless);
      set;
   }

   /// <summary>
   /// Indicates that <typeparamref name="T3"/> is a stateless type that carries no meaningful instance data.
   /// Stateless types reduce memory footprint by storing only the discriminator index rather than type data.
   /// The generated code will return <c>default(T3)</c> from accessors like <c>AsT3</c> and <c>Value</c>.
   /// It is recommended to use struct types for stateless members to avoid null-handling complexity.
   /// For a reference type, a <see cref="Nullable{T}"/> or a type parameter without a <c>struct</c> constraint, a compilation with C# 15 union support (C# 15 or later and the type <c>System.Runtime.CompilerServices.UnionAttribute</c>) needs <c>SkipCSharpUnion</c> = <c>true</c> (TTRESG086).
   /// </summary>
   public bool T3IsStateless { get; set; }

   /// <summary>
   /// Changes the name of all members regarding <typeparamref name="T4"/>.
   /// By default, the type name is used.
   /// </summary>
   public string? T4Name { get; set; }

   /// <summary>
   /// Makes the type argument <typeparamref name="T4"/> a nullable reference type.
   /// If <typeparamref name="T4"/> is a struct, the generated code ignores this setting; the property still returns an explicitly assigned value.
   /// </summary>
   /// <remarks>
   /// Returns <c>true</c> when explicitly set to <c>true</c> or when <see cref="T4IsStateless"/> is <c>true</c> and T4 is a reference type (since <c>default(T)</c> for reference types equals <c>null</c>).
   /// </remarks>
   public bool T4IsNullableReferenceType
   {
      get => field || (!typeof(T4).IsValueType && T4IsStateless);
      set;
   }

   /// <summary>
   /// Indicates that <typeparamref name="T4"/> is a stateless type that carries no meaningful instance data.
   /// Stateless types reduce memory footprint by storing only the discriminator index rather than type data.
   /// The generated code will return <c>default(T4)</c> from accessors like <c>AsT4</c> and <c>Value</c>.
   /// It is recommended to use struct types for stateless members to avoid null-handling complexity.
   /// For a reference type, a <see cref="Nullable{T}"/> or a type parameter without a <c>struct</c> constraint, a compilation with C# 15 union support (C# 15 or later and the type <c>System.Runtime.CompilerServices.UnionAttribute</c>) needs <c>SkipCSharpUnion</c> = <c>true</c> (TTRESG086).
   /// </summary>
   public bool T4IsStateless { get; set; }

   /// <summary>
   /// Changes the name of all members regarding <typeparamref name="T5"/>.
   /// By default, the type name is used.
   /// </summary>
   public string? T5Name { get; set; }

   /// <summary>
   /// Makes the type argument <typeparamref name="T5"/> a nullable reference type.
   /// If <typeparamref name="T5"/> is a struct, the generated code ignores this setting; the property still returns an explicitly assigned value.
   /// </summary>
   /// <remarks>
   /// Returns <c>true</c> when explicitly set to <c>true</c> or when <see cref="T5IsStateless"/> is <c>true</c> and T5 is a reference type (since <c>default(T)</c> for reference types equals <c>null</c>).
   /// </remarks>
   public bool T5IsNullableReferenceType
   {
      get => field || (!typeof(T5).IsValueType && T5IsStateless);
      set;
   }

   /// <summary>
   /// Indicates that <typeparamref name="T5"/> is a stateless type that carries no meaningful instance data.
   /// Stateless types reduce memory footprint by storing only the discriminator index rather than type data.
   /// The generated code will return <c>default(T5)</c> from accessors like <c>AsT5</c> and <c>Value</c>.
   /// It is recommended to use struct types for stateless members to avoid null-handling complexity.
   /// For a reference type, a <see cref="Nullable{T}"/> or a type parameter without a <c>struct</c> constraint, a compilation with C# 15 union support (C# 15 or later and the type <c>System.Runtime.CompilerServices.UnionAttribute</c>) needs <c>SkipCSharpUnion</c> = <c>true</c> (TTRESG086).
   /// </summary>
   public bool T5IsStateless { get; set; }
}

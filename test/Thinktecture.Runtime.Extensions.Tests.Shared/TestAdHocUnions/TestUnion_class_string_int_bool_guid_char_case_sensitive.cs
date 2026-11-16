using System;

namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<string, int, bool, Guid, char>(SwitchMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads,
                                           MapMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads,
                                           DefaultStringComparison = StringComparison.Ordinal)]
public partial class TestUnion_class_string_int_bool_guid_char_case_sensitive;

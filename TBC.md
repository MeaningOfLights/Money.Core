# Topics for Review

The following API and product decisions are suitable for discussion before a stable `1.0` release.
They are design choices rather than known implementation defects.

- Should the public namespace remain `MoneyCore`, or become `Money.Core` to align with the package name?
- Should `Currency` accept any well-formed three-letter code, or validate codes against a maintained currency catalogue?
- Should localized formatting always reject culture and currency mismatches, or offer an explicit opt-in override?
- Should `MoneyWordFormatter` remain in the core package, or move to a separate localization package?
- Does the clearer `text` parsing parameter justify the narrow CA1725 suppression required by the `IParsable<T>` convention?
- Should `Money` remain a `readonly struct`, or become a `readonly record struct`?
- Is the current public API appropriately scoped for a stable `1.0` release?

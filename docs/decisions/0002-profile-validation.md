# ADR 0002 · Data-only profile validation

## Context

Profile authors need a stable interchange format and useful errors when importing configuration. A profile can name a target executable and select addresses and values, so parsing must complete before a session can run any action.

## Decision

Use a versioned JSON Schema, strict System.Text.Json deserialization, and domain validation for relationships such as duplicate identifiers and shortcut conflicts. Bind imported records to built-in cheat behaviors by enum. Module-relative address paths require an expected layout value. The fixture provider has a separate layout contract tied to the fixture's descriptor and expected fields.

## Alternatives

Hand-written validation alone would reduce the build's dependencies and require maintaining the interchange schema and runtime rules independently. Allowing arbitrary scripts or plug-in paths in profile JSON would make loading profiles equivalent to running code from the profile's author.

## Consequences

New cheat behavior requires checked-in, compiled code. New profiles can combine existing behaviors without a code change. Layout checks are read preconditions for writes, and the target can change its own memory after a check.

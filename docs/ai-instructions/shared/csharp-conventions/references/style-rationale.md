# Rationale for style choices

These personal defaults originated in Kizamu. Respect other existing conventions.

## Omit default private access

Explicit access modifiers help readers. Where C# defaults to private, stating only departures preserves that information. Use the equivalent of `.editorconfig`'s `omit_if_default` and keep public access clear.

## Field names without prefixes

`_camelCase` and `s_camelCase` identify fields and statics and prevent collisions. Prefer uncluttered names, declarations and types. Qualify collisions with `this.` and convey static status through declarations and type-qualified access when needed.

These personal choices differ from explicit modifiers and `_` / `s_` prefixes in Microsoft style. Follow .NET public naming such as PascalCase.

Compare Microsoft Learn and IDE0040 options like `for_non_interface_members`. Neither C# syntax nor any universal rule mandates these choices. Visual Studio defaults, Framework Design Guidelines and Microsoft codebases vary.

## Temporaries and abstraction

English names may add little in Japanese specification tests. Use variables for concepts, evaluation count, reuse or debugging. Otherwise prefer direct expressions. Avoid inlining for its own sake.

Abstract to localize current responsibilities and reasons to change. Avoid empty mechanisms for speculative features.

<!-- markdownlint-capture -->
<!-- markdownlint-disable -->

# Code Metrics

This file is dynamically maintained by a bot, *please do not* edit this by hand. It represents various [code metrics](https://aka.ms/dotnet/code-metrics), such as cyclomatic complexity, maintainability index, and so on.

<div id='apphost'></div>

## AppHost :heavy_check_mark:

The *AppHost.csproj* project file contains:

- 1 namespaces.
- 1 named types.
- 42 total lines of source code.
- Approximately 18 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="global+namespace">
    &lt;global namespace&gt; :heavy_check_mark:
  </strong>
</summary>
<br>

The `<global namespace>` namespace contains 1 named types.

- 1 named types.
- 42 total lines of source code.
- Approximately 18 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="program$">
    &lt;Program&gt;$ :heavy_check_mark:
  </strong>
</summary>
<br>

- The `<Program>$` contains 1 members.
- 42 total lines of source code.
- Approximately 18 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/AppHost/AppHost.cs#L10' title='<top-level-statements-entry-point>'>10</a> | 63 | 2 :heavy_check_mark: | 0 | 6 | 42 / 9 |

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

</details>

<a href="#apphost">:top: back to AppHost</a>

<div id='domain'></div>

## Domain :heavy_check_mark:

The *Domain.csproj* project file contains:

- 3 namespaces.
- 5 named types.
- 343 total lines of source code.
- Approximately 35 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="domain-abstractions">
    Domain.Abstractions :heavy_check_mark:
  </strong>
</summary>
<br>

The `Domain.Abstractions` namespace contains 3 named types.

- 3 named types.
- 286 total lines of source code.
- Approximately 33 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="result">
    Result :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Result` contains 15 members.
- 146 total lines of source code.
- Approximately 18 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L62' title='Result.Result(bool success, string? errorMessage = null, ResultErrorCode errorCode = default(ResultErrorCode), object? details = null)'>62</a> | 65 | 1 :heavy_check_mark: | 0 | 2 | 15 / 7 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L94' title='object? Result.Details'>94</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 4 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L84' title='string? Result.Error'>84</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 4 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L89' title='ResultErrorCode Result.ErrorCode'>89</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 4 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L110' title='Result Result.Fail(string errorMessage)'>110</a> | 97 | 1 :heavy_check_mark: | 0 | 0 | 9 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L121' title='Result Result.Fail(string errorMessage, ResultErrorCode code)'>121</a> | 94 | 1 :heavy_check_mark: | 0 | 1 | 10 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L133' title='Result Result.Fail(string errorMessage, ResultErrorCode code, object? details)'>133</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 11 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L155' title='Result<T> Result.Fail<T>(string errorMessage)'>155</a> | 97 | 1 :heavy_check_mark: | 0 | 1 | 10 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L167' title='Result<T> Result.Fail<T>(string errorMessage, ResultErrorCode code)'>167</a> | 94 | 1 :heavy_check_mark: | 0 | 2 | 11 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L180' title='Result<T> Result.Fail<T>(string errorMessage, ResultErrorCode code, object? details)'>180</a> | 93 | 1 :heavy_check_mark: | 0 | 3 | 12 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L79' title='bool Result.Failure'>79</a> | 100 | 2 :heavy_check_mark: | 0 | 1 | 4 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L191' title='Result<T> Result.FromValue<T>(T? value)'>191</a> | 96 | 1 :heavy_check_mark: | 0 | 1 | 10 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L100' title='Result Result.Ok()'>100</a> | 96 | 1 :heavy_check_mark: | 0 | 2 | 8 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L144' title='Result<T> Result.Ok<T>(T value)'>144</a> | 94 | 1 :heavy_check_mark: | 0 | 3 | 10 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L74' title='bool Result.Success'>74</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 4 / 0 |

<a href="#Result-class-diagram">:link: to `Result` class diagram</a>

<a href="#domain-abstractions">:top: back to Domain.Abstractions</a>

</details>

<details>
<summary>
  <strong id="resultt">
    Result&lt;T&gt; :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Result<T>` contains 10 members.
- 100 total lines of source code.
- Approximately 13 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L211' title='Result<T>.Result(T? value, bool success, string? errorMessage = null, ResultErrorCode errorCode = default(ResultErrorCode), object? details = null)'>211</a> | 70 | 1 :heavy_check_mark: | 0 | 3 | 14 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L254' title='Result<T> Result<T>.Fail(string errorMessage)'>254</a> | 97 | 1 :heavy_check_mark: | 0 | 0 | 9 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L265' title='Result<T> Result<T>.Fail(string errorMessage, ResultErrorCode code)'>265</a> | 94 | 1 :heavy_check_mark: | 0 | 1 | 10 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L277' title='Result<T> Result<T>.Fail(string errorMessage, ResultErrorCode code, object? details)'>277</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 11 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L244' title='Result<T> Result<T>.FromValue(T? value)'>244</a> | 89 | 2 :heavy_check_mark: | 0 | 1 | 12 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L218' title='string Result<T>.NullValueError'>218</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L231' title='Result<T> Result<T>.Ok(T? value)'>231</a> | 94 | 1 :heavy_check_mark: | 0 | 2 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L292' title='Result<T>.implicit operator Result<T>(T? value)'>292</a> | 84 | 1 :heavy_check_mark: | 0 | 2 | 15 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L229' title='T? Result<T>.ToValue()'>229</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 5 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L223' title='T? Result<T>.Value'>223</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 4 / 0 |

<a href="#Result&lt;T&gt;-class-diagram">:link: to `Result&lt;T&gt;` class diagram</a>

<a href="#domain-abstractions">:top: back to Domain.Abstractions</a>

</details>

<details>
<summary>
  <strong id="resulterrorcode">
    ResultErrorCode :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ResultErrorCode` contains 6 members.
- 35 total lines of source code.
- Approximately 2 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L27' title='ResultErrorCode.Concurrency'>27</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 4 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L42' title='ResultErrorCode.Conflict'>42</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 4 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L22' title='ResultErrorCode.None'>22</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 3 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L32' title='ResultErrorCode.NotFound'>32</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 4 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L47' title='ResultErrorCode.Unauthorized'>47</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 4 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Abstractions/Result.cs#L37' title='ResultErrorCode.Validation'>37</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 4 / 1 |

<a href="#ResultErrorCode-class-diagram">:link: to `ResultErrorCode` class diagram</a>

<a href="#domain-abstractions">:top: back to Domain.Abstractions</a>

</details>

</details>

<details>
<summary>
  <strong id="domain-constants">
    Domain.Constants :heavy_check_mark:
  </strong>
</summary>
<br>

The `Domain.Constants` namespace contains 1 named types.

- 1 named types.
- 50 total lines of source code.
- Approximately 2 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

<details>
<summary>
  <strong id="applicationconstants">
    ApplicationConstants :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ApplicationConstants` contains 6 members.
- 39 total lines of source code.
- Approximately 2 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Constants/ApplicationConstants.cs#L24' title='string ApplicationConstants.AdminPolicy'>24</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Constants/ApplicationConstants.cs#L29' title='string ApplicationConstants.AdminRole'>29</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Constants/ApplicationConstants.cs#L49' title='string ApplicationConstants.AppName'>49</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Constants/ApplicationConstants.cs#L39' title='string ApplicationConstants.PaletteCookie'>39</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Constants/ApplicationConstants.cs#L34' title='string ApplicationConstants.ThemeCookie'>34</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/Domain/Constants/ApplicationConstants.cs#L44' title='string ApplicationConstants.Website'>44</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#ApplicationConstants-class-diagram">:link: to `ApplicationConstants` class diagram</a>

<a href="#domain-constants">:top: back to Domain.Constants</a>

</details>

</details>

<details>
<summary>
  <strong id="domain">
    Domain :question:
  </strong>
</summary>
<br>

The `Domain` namespace contains 1 named types.

- 1 named types.
- 7 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

<details>
<summary>
  <strong id="assemblymarker">
    AssemblyMarker :question:
  </strong>
</summary>
<br>

- The `AssemblyMarker` contains 0 members.
- 4 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#AssemblyMarker-class-diagram">:link: to `AssemblyMarker` class diagram</a>

<a href="#domain">:top: back to Domain</a>

</details>

</details>

<a href="#domain">:top: back to Domain</a>

<div id='servicedefaults'></div>

## ServiceDefaults :heavy_check_mark:

The *ServiceDefaults.csproj* project file contains:

- 1 namespaces.
- 1 named types.
- 91 total lines of source code.
- Approximately 24 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="servicedefaults">
    ServiceDefaults :heavy_check_mark:
  </strong>
</summary>
<br>

The `ServiceDefaults` namespace contains 1 named types.

- 1 named types.
- 91 total lines of source code.
- Approximately 24 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="servicedefaultsextensions">
    ServiceDefaultsExtensions :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ServiceDefaultsExtensions` contains 7 members.
- 88 total lines of source code.
- Approximately 24 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/ServiceDefaults/ServiceDefaultsExtensions.cs#L43' title='TBuilder ServiceDefaultsExtensions.AddServiceDefaults<TBuilder>(TBuilder builder)'>43</a> | 77 | 1 :heavy_check_mark: | 0 | 1 | 19 / 5 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/ServiceDefaults/ServiceDefaultsExtensions.cs#L32' title='string ServiceDefaultsExtensions.AlivenessEndpointPath'>32</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/ServiceDefaults/ServiceDefaultsExtensions.cs#L79' title='void ServiceDefaultsExtensions.ConfigureOpenTelemetry(IHostApplicationBuilder builder)'>79</a> | 65 | 2 :heavy_check_mark: | 0 | 3 | 26 / 10 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/ServiceDefaults/ServiceDefaultsExtensions.cs#L30' title='string ServiceDefaultsExtensions.HealthEndpointPath'>30</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/ServiceDefaults/ServiceDefaultsExtensions.cs#L106' title='bool ServiceDefaultsExtensions.IsHealthEndpoint(PathString path)'>106</a> | 91 | 2 :heavy_check_mark: | 0 | 2 | 5 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/ServiceDefaults/ServiceDefaultsExtensions.cs#L34' title='string ServiceDefaultsExtensions.LiveTag'>34</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/ServiceDefaults/ServiceDefaultsExtensions.cs#L61' title='WebApplication ServiceDefaultsExtensions.MapDefaultEndpoints(WebApplication app)'>61</a> | 72 | 2 :heavy_check_mark: | 0 | 3 | 22 / 6 |

<a href="#ServiceDefaultsExtensions-class-diagram">:link: to `ServiceDefaultsExtensions` class diagram</a>

<a href="#servicedefaults">:top: back to ServiceDefaults</a>

</details>

</details>

<a href="#servicedefaults">:top: back to ServiceDefaults</a>

<div id='ui'></div>

## UI :heavy_check_mark:

The *UI.csproj* project file contains:

- 7 namespaces.
- 28 named types.
- 1,372 total lines of source code.
- Approximately 274 lines of executable code.
- The highest cyclomatic complexity is 7 :heavy_check_mark:.

<details>
<summary>
  <strong id="global+namespace">
    &lt;global namespace&gt; :heavy_check_mark:
  </strong>
</summary>
<br>

The `<global namespace>` namespace contains 1 named types.

- 1 named types.
- 79 total lines of source code.
- Approximately 58 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

<details>
<summary>
  <strong id="program$">
    &lt;Program&gt;$ :heavy_check_mark:
  </strong>
</summary>
<br>

- The `<Program>$` contains 1 members.
- 79 total lines of source code.
- Approximately 58 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Program.cs#L10' title='<top-level-statements-entry-point>'>10</a> | 52 | 5 :heavy_check_mark: | 0 | 6 | 79 / 29 |

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-components-features-authentication">
    UI.Components.Features.Authentication :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Components.Features.Authentication` namespace contains 5 named types.

- 5 named types.
- 348 total lines of source code.
- Approximately 92 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

<details>
<summary>
  <strong id="auth0options">
    Auth0Options :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Auth0Options` contains 6 members.
- 41 total lines of source code.
- Approximately 16 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/Auth0Options.cs#L41' title='string Auth0Options.ClientId'>41</a> | 100 | 2 :heavy_check_mark: | 0 | 2 | 5 / 3 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/Auth0Options.cs#L47' title='string Auth0Options.ClientSecret'>47</a> | 100 | 2 :heavy_check_mark: | 0 | 2 | 5 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/Auth0Options.cs#L27' title='string Auth0Options.DefaultRoleClaimType'>27</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/Auth0Options.cs#L35' title='string Auth0Options.Domain'>35</a> | 100 | 2 :heavy_check_mark: | 0 | 3 | 7 / 5 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/Auth0Options.cs#L53' title='string Auth0Options.RoleClaimType'>53</a> | 100 | 2 :heavy_check_mark: | 0 | 2 | 5 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/Auth0Options.cs#L22' title='string Auth0Options.SectionName'>22</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#Auth0Options-class-diagram">:link: to `Auth0Options` class diagram</a>

<a href="#ui-components-features-authentication">:top: back to UI.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="authenticationendpoints">
    AuthenticationEndpoints :heavy_check_mark:
  </strong>
</summary>
<br>

- The `AuthenticationEndpoints` contains 7 members.
- 75 total lines of source code.
- Approximately 14 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/AuthenticationEndpoints.cs#L40' title='string AuthenticationEndpoints.AccessDeniedPath'>40</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/AuthenticationEndpoints.cs#L59' title='ChallengeHttpResult AuthenticationEndpoints.Login(string? returnUrl)'>59</a> | 86 | 1 :heavy_check_mark: | 0 | 6 | 8 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/AuthenticationEndpoints.cs#L30' title='string AuthenticationEndpoints.LoginPath'>30</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/AuthenticationEndpoints.cs#L78' title='Task<Results<SignOutHttpResult, RedirectHttpResult>> AuthenticationEndpoints.LogoutAsync(HttpContext context, IAntiforgery antiforgery)'>78</a> | 76 | 2 :heavy_check_mark: | 0 | 9 | 20 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/AuthenticationEndpoints.cs#L68' title='StatusCodeHttpResult AuthenticationEndpoints.LogoutMethodNotAllowed(HttpResponse response)'>68</a> | 93 | 1 :heavy_check_mark: | 0 | 3 | 6 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/AuthenticationEndpoints.cs#L35' title='string AuthenticationEndpoints.LogoutPath'>35</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/AuthenticationEndpoints.cs#L47' title='IEndpointRouteBuilder AuthenticationEndpoints.MapAuthenticationEndpoints(IEndpointRouteBuilder endpoints)'>47</a> | 78 | 1 :heavy_check_mark: | 0 | 2 | 16 / 4 |

<a href="#AuthenticationEndpoints-class-diagram">:link: to `AuthenticationEndpoints` class diagram</a>

<a href="#ui-components-features-authentication">:top: back to UI.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="authenticationfeature">
    AuthenticationFeature :heavy_check_mark:
  </strong>
</summary>
<br>

- The `AuthenticationFeature` contains 2 members.
- 89 total lines of source code.
- Approximately 27 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/AuthenticationFeature.cs#L33' title='IServiceCollection AuthenticationFeature.AddAuthenticationFeature(IServiceCollection services, IConfiguration configuration)'>33</a> | 53 | 4 :heavy_check_mark: | 0 | 11 | 62 / 23 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/AuthenticationFeature.cs#L95' title='Func<RedirectContext<CookieAuthenticationOptions>, Task> AuthenticationFeature.WithRelativeRedirectUri(Func<RedirectContext<CookieAuthenticationOptions>, Task> redirect)'>95</a> | 75 | 4 :heavy_check_mark: | 0 | 7 | 19 / 4 |

<a href="#AuthenticationFeature-class-diagram">:link: to `AuthenticationFeature` class diagram</a>

<a href="#ui-components-features-authentication">:top: back to UI.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="greetingname">
    GreetingName :heavy_check_mark:
  </strong>
</summary>
<br>

- The `GreetingName` contains 5 members.
- 42 total lines of source code.
- Approximately 9 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/GreetingName.cs#L30' title='string[] GreetingName.ClaimTypesInOrder'>30</a> | 87 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/GreetingName.cs#L26' title='string GreetingName.EmailClaimType'>26</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/GreetingName.cs#L41' title='string? GreetingName.For(ClaimsPrincipal user)'>41</a> | 70 | 2 :heavy_check_mark: | 0 | 3 | 22 / 7 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/GreetingName.cs#L20' title='string GreetingName.NameClaimType'>20</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/GreetingName.cs#L23' title='string GreetingName.NicknameClaimType'>23</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#GreetingName-class-diagram">:link: to `GreetingName` class diagram</a>

<a href="#ui-components-features-authentication">:top: back to UI.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="roleclaimstransformation">
    RoleClaimsTransformation :heavy_check_mark:
  </strong>
</summary>
<br>

- The `RoleClaimsTransformation` contains 5 members.
- 86 total lines of source code.
- Approximately 26 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/RoleClaimsTransformation.cs#L25' title='string RoleClaimsTransformation._roleClaimType'>25</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/RoleClaimsTransformation.cs#L31' title='RoleClaimsTransformation.RoleClaimsTransformation(IOptions<Auth0Options> options)'>31</a> | 88 | 1 :heavy_check_mark: | 0 | 3 | 10 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/RoleClaimsTransformation.cs#L75' title='IEnumerable<string> RoleClaimsTransformation.ParseRoles(string value)'>75</a> | 71 | 4 :heavy_check_mark: | 0 | 2 | 16 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/RoleClaimsTransformation.cs#L39' title='Task<ClaimsPrincipal> RoleClaimsTransformation.TransformAsync(ClaimsPrincipal principal)'>39</a> | 61 | 3 :heavy_check_mark: | 0 | 8 | 34 / 13 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Authentication/RoleClaimsTransformation.cs#L91' title='bool RoleClaimsTransformation.TryParseJsonArray(string value, out string[]? roles)'>91</a> | 75 | 2 :heavy_check_mark: | 0 | 2 | 14 / 5 |

<a href="#RoleClaimsTransformation-class-diagram">:link: to `RoleClaimsTransformation` class diagram</a>

<a href="#ui-components-features-authentication">:top: back to UI.Components.Features.Authentication</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-components-layout">
    UI.Components.Layout :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Components.Layout` namespace contains 4 named types.

- 4 named types.
- 145 total lines of source code.
- Approximately 30 lines of executable code.
- The highest cyclomatic complexity is 7 :heavy_check_mark:.

<details>
<summary>
  <strong id="buildinfo">
    BuildInfo :heavy_check_mark:
  </strong>
</summary>
<br>

- The `BuildInfo` contains 4 members.
- 18 total lines of source code.
- Approximately 4 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Layout/BuildInfo.cs#L31' title='BuildInfo.BuildInfo(string Release, string Commit, string RepositoryUrl)'>31</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 18 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Layout/BuildInfo.cs#L31' title='string BuildInfo.Commit'>31</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Layout/BuildInfo.cs#L31' title='string BuildInfo.Release'>31</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Layout/BuildInfo.cs#L31' title='string BuildInfo.RepositoryUrl'>31</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |

<a href="#BuildInfo-class-diagram">:link: to `BuildInfo` class diagram</a>

<a href="#ui-components-layout">:top: back to UI.Components.Layout</a>

</details>

<details>
<summary>
  <strong id="commitlabel">
    CommitLabel :heavy_check_mark:
  </strong>
</summary>
<br>

- The `CommitLabel` contains 5 members.
- 30 total lines of source code.
- Approximately 8 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Layout/CommitLabel.cs#L19' title='CommitLabel.CommitLabel(string Text, string Link)'>19</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 30 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Layout/CommitLabel.cs#L32' title='CommitLabel CommitLabel.FromCommit(string commit, string repositoryUrl)'>32</a> | 65 | 4 :heavy_check_mark: | 0 | 5 | 20 / 7 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Layout/CommitLabel.cs#L19' title='string CommitLabel.Link'>19</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Layout/CommitLabel.cs#L21' title='int CommitLabel.ShortLength'>21</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Layout/CommitLabel.cs#L19' title='string CommitLabel.Text'>19</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |

<a href="#CommitLabel-class-diagram">:link: to `CommitLabel` class diagram</a>

<a href="#ui-components-layout">:top: back to UI.Components.Layout</a>

</details>

<details>
<summary>
  <strong id="releaselabel">
    ReleaseLabel :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ReleaseLabel` contains 5 members.
- 50 total lines of source code.
- Approximately 14 lines of executable code.
- The highest cyclomatic complexity is 7 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Layout/ReleaseLabel.cs#L23' title='ReleaseLabel.ReleaseLabel(string Text, string Link)'>23</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 50 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Layout/ReleaseLabel.cs#L39' title='ReleaseLabel ReleaseLabel.FromDescribe(string describeOutput, string repositoryUrl)'>39</a> | 57 | 7 :heavy_check_mark: | 0 | 5 | 37 / 13 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Layout/ReleaseLabel.cs#L23' title='string ReleaseLabel.Link'>23</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Layout/ReleaseLabel.cs#L25' title='string ReleaseLabel.NoRelease'>25</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Layout/ReleaseLabel.cs#L23' title='string ReleaseLabel.Text'>23</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |

<a href="#ReleaseLabel-class-diagram">:link: to `ReleaseLabel` class diagram</a>

<a href="#ui-components-layout">:top: back to UI.Components.Layout</a>

</details>

<details>
<summary>
  <strong id="repositorylink">
    RepositoryLink :heavy_check_mark:
  </strong>
</summary>
<br>

- The `RepositoryLink` contains 1 members.
- 27 total lines of source code.
- Approximately 4 lines of executable code.
- The highest cyclomatic complexity is 3 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Layout/RepositoryLink.cs#L23' title='string RepositoryLink.BaseFrom(string repositoryUrl)'>23</a> | 75 | 3 :heavy_check_mark: | 0 | 3 | 21 / 4 |

<a href="#RepositoryLink-class-diagram">:link: to `RepositoryLink` class diagram</a>

<a href="#ui-components-layout">:top: back to UI.Components.Layout</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-components-features-palettes">
    UI.Components.Features.Palettes :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Components.Features.Palettes` namespace contains 7 named types.

- 7 named types.
- 356 total lines of source code.
- Approximately 42 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

<details>
<summary>
  <strong id="palette">
    Palette :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Palette` contains 17 members.
- 57 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L25' title='Palette.Amber'>25</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L49' title='Palette.Blue'>49</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L43' title='Palette.Cyan'>43</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L37' title='Palette.Emerald'>37</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L61' title='Palette.Fuchsia'>61</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L34' title='Palette.Green'>34</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L52' title='Palette.Indigo'>52</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L31' title='Palette.Lime'>31</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L22' title='Palette.Orange'>22</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L64' title='Palette.Pink'>64</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L58' title='Palette.Purple'>58</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L19' title='Palette.Red'>19</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L67' title='Palette.Rose'>67</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L46' title='Palette.Sky'>46</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L40' title='Palette.Teal'>40</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L55' title='Palette.Violet'>55</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/Palette.cs#L28' title='Palette.Yellow'>28</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 2 / 0 |

<a href="#Palette-class-diagram">:link: to `Palette` class diagram</a>

<a href="#ui-components-features-palettes">:top: back to UI.Components.Features.Palettes</a>

</details>

<details>
<summary>
  <strong id="paletteendpoints">
    PaletteEndpoints :heavy_check_mark:
  </strong>
</summary>
<br>

- The `PaletteEndpoints` contains 5 members.
- 79 total lines of source code.
- Approximately 17 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/PaletteEndpoints.cs#L36' title='IEndpointRouteBuilder PaletteEndpoints.MapPaletteEndpoints(IEndpointRouteBuilder endpoints)'>36</a> | 83 | 1 :heavy_check_mark: | 0 | 2 | 15 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/PaletteEndpoints.cs#L47' title='StatusCodeHttpResult PaletteEndpoints.MethodNotAllowed(HttpResponse response)'>47</a> | 93 | 1 :heavy_check_mark: | 0 | 3 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/PaletteEndpoints.cs#L86' title='CookieOptions PaletteEndpoints.PaletteCookieOptions()'>86</a> | 91 | 1 :heavy_check_mark: | 0 | 2 | 14 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/PaletteEndpoints.cs#L29' title='string PaletteEndpoints.Path'>29</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/PaletteEndpoints.cs#L56' title='Task<Results<RedirectHttpResult, ProblemHttpResult>> PaletteEndpoints.PostAsync(HttpContext context, IAntiforgery antiforgery, SetPaletteHandler handler)'>56</a> | 62 | 4 :heavy_check_mark: | 0 | 15 | 29 / 10 |

<a href="#PaletteEndpoints-class-diagram">:link: to `PaletteEndpoints` class diagram</a>

<a href="#ui-components-features-palettes">:top: back to UI.Components.Features.Palettes</a>

</details>

<details>
<summary>
  <strong id="paletteextensions">
    PaletteExtensions :heavy_check_mark:
  </strong>
</summary>
<br>

- The `PaletteExtensions` contains 6 members.
- 89 total lines of source code.
- Approximately 9 lines of executable code.
- The highest cyclomatic complexity is 3 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/PaletteExtensions.cs#L21' title='PaletteExtensions.PaletteExtensions(Palette palette)'>21</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 2 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/PaletteExtensions.cs#L27' title='Palette PaletteExtensions.Default'>27</a> | 100 | 2 :heavy_check_mark: | 0 | 1 | 5 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/PaletteExtensions.cs#L35' title='Palette PaletteExtensions.FromCookie(string? value)'>35</a> | 82 | 3 :heavy_check_mark: | 0 | 3 | 18 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/PaletteExtensions.cs#L75' title='string PaletteExtensions.SwatchClass()'>75</a> | 84 | 1 :heavy_check_mark: | 0 | 4 | 30 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/PaletteExtensions.cs#L52' title='string PaletteExtensions.ToCookieValue()'>52</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 11 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/PaletteExtensions.cs#L65' title='string? PaletteExtensions.ToDataPalette()'>65</a> | 96 | 2 :heavy_check_mark: | 0 | 2 | 9 / 1 |

<a href="#PaletteExtensions-class-diagram">:link: to `PaletteExtensions` class diagram</a>

<a href="#ui-components-features-palettes">:top: back to UI.Components.Features.Palettes</a>

</details>

<details>
<summary>
  <strong id="palettefeature">
    PaletteFeature :heavy_check_mark:
  </strong>
</summary>
<br>

- The `PaletteFeature` contains 1 members.
- 18 total lines of source code.
- Approximately 3 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/PaletteFeature.cs#L24' title='IServiceCollection PaletteFeature.AddPaletteFeature(IServiceCollection services)'>24</a> | 89 | 1 :heavy_check_mark: | 0 | 2 | 12 / 3 |

<a href="#PaletteFeature-class-diagram">:link: to `PaletteFeature` class diagram</a>

<a href="#ui-components-features-palettes">:top: back to UI.Components.Features.Palettes</a>

</details>

<details>
<summary>
  <strong id="setpalettecommand">
    SetPaletteCommand :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SetPaletteCommand` contains 2 members.
- 5 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/SetPaletteCommand.cs#L16' title='SetPaletteCommand.SetPaletteCommand(string? Value)'>16</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 5 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/SetPaletteCommand.cs#L16' title='string? SetPaletteCommand.Value'>16</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |

<a href="#SetPaletteCommand-class-diagram">:link: to `SetPaletteCommand` class diagram</a>

<a href="#ui-components-features-palettes">:top: back to UI.Components.Features.Palettes</a>

</details>

<details>
<summary>
  <strong id="setpalettecommandvalidator">
    SetPaletteCommandValidator :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SetPaletteCommandValidator` contains 2 members.
- 20 total lines of source code.
- Approximately 5 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/SetPaletteCommandValidator.cs#L25' title='SetPaletteCommandValidator.SetPaletteCommandValidator()'>25</a> | 79 | 2 :heavy_check_mark: | 0 | 2 | 11 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/SetPaletteCommandValidator.cs#L19' title='HashSet<string> SetPaletteCommandValidator.HueNames'>19</a> | 90 | 0 :heavy_check_mark: | 0 | 2 | 1 / 2 |

<a href="#SetPaletteCommandValidator-class-diagram">:link: to `SetPaletteCommandValidator` class diagram</a>

<a href="#ui-components-features-palettes">:top: back to UI.Components.Features.Palettes</a>

</details>

<details>
<summary>
  <strong id="setpalettehandler">
    SetPaletteHandler :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SetPaletteHandler` contains 3 members.
- 42 total lines of source code.
- Approximately 8 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/SetPaletteHandler.cs#L22' title='IValidator<SetPaletteCommand> SetPaletteHandler._validator'>22</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/SetPaletteHandler.cs#L28' title='SetPaletteHandler.SetPaletteHandler(IValidator<SetPaletteCommand> validator)'>28</a> | 88 | 1 :heavy_check_mark: | 0 | 3 | 10 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Palettes/SetPaletteHandler.cs#L44' title='Result<Palette> SetPaletteHandler.Handle(SetPaletteCommand command)'>44</a> | 71 | 2 :heavy_check_mark: | 0 | 8 | 23 / 6 |

<a href="#SetPaletteHandler-class-diagram">:link: to `SetPaletteHandler` class diagram</a>

<a href="#ui-components-features-palettes">:top: back to UI.Components.Features.Palettes</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-security">
    UI.Security :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Security` namespace contains 1 named types.

- 1 named types.
- 54 total lines of source code.
- Approximately 12 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

<details>
<summary>
  <strong id="localreturnurl">
    LocalReturnUrl :heavy_check_mark:
  </strong>
</summary>
<br>

- The `LocalReturnUrl` contains 3 members.
- 51 total lines of source code.
- Approximately 12 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Security/LocalReturnUrl.cs#L50' title='bool LocalReturnUrl.IsLocal(string? returnUrl)'>50</a> | 71 | 5 :heavy_check_mark: | 0 | 3 | 17 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Security/LocalReturnUrl.cs#L31' title='string LocalReturnUrl.OrRoot(string? returnUrl)'>31</a> | 69 | 3 :heavy_check_mark: | 0 | 4 | 24 / 6 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Security/LocalReturnUrl.cs#L20' title='Uri LocalReturnUrl.s_anyOrigin'>20</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |

<a href="#LocalReturnUrl-class-diagram">:link: to `LocalReturnUrl` class diagram</a>

<a href="#ui-security">:top: back to UI.Security</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-components-shared">
    UI.Components.Shared :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Components.Shared` namespace contains 3 named types.

- 3 named types.
- 98 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

<details>
<summary>
  <strong id="badgetone">
    BadgeTone :heavy_check_mark:
  </strong>
</summary>
<br>

- The `BadgeTone` contains 6 members.
- 35 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Shared/BadgeTone.cs#L25' title='BadgeTone.Accent'>25</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 4 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Shared/BadgeTone.cs#L45' title='BadgeTone.Amber'>45</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 4 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Shared/BadgeTone.cs#L40' title='BadgeTone.Emerald'>40</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 4 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Shared/BadgeTone.cs#L20' title='BadgeTone.Neutral'>20</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 3 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Shared/BadgeTone.cs#L30' title='BadgeTone.Sky'>30</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 4 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Shared/BadgeTone.cs#L35' title='BadgeTone.Violet'>35</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 4 / 0 |

<a href="#BadgeTone-class-diagram">:link: to `BadgeTone` class diagram</a>

<a href="#ui-components-shared">:top: back to UI.Components.Shared</a>

</details>

<details>
<summary>
  <strong id="buttonkind">
    ButtonKind :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ButtonKind` contains 2 members.
- 15 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Shared/ButtonKind.cs#L20' title='ButtonKind.Primary'>20</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 3 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Shared/ButtonKind.cs#L25' title='ButtonKind.Secondary'>25</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 4 / 0 |

<a href="#ButtonKind-class-diagram">:link: to `ButtonKind` class diagram</a>

<a href="#ui-components-shared">:top: back to UI.Components.Shared</a>

</details>

<details>
<summary>
  <strong id="cardsize">
    CardSize :heavy_check_mark:
  </strong>
</summary>
<br>

- The `CardSize` contains 2 members.
- 15 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Shared/CardSize.cs#L20' title='CardSize.Hero'>20</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 3 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Shared/CardSize.cs#L25' title='CardSize.Section'>25</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 4 / 0 |

<a href="#CardSize-class-diagram">:link: to `CardSize` class diagram</a>

<a href="#ui-components-shared">:top: back to UI.Components.Shared</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-components-features-themes">
    UI.Components.Features.Themes :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Components.Features.Themes` namespace contains 7 named types.

- 7 named types.
- 292 total lines of source code.
- Approximately 40 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

<details>
<summary>
  <strong id="setthemecommand">
    SetThemeCommand :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SetThemeCommand` contains 2 members.
- 5 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/SetThemeCommand.cs#L16' title='SetThemeCommand.SetThemeCommand(string? Value)'>16</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 5 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/SetThemeCommand.cs#L16' title='string? SetThemeCommand.Value'>16</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |

<a href="#SetThemeCommand-class-diagram">:link: to `SetThemeCommand` class diagram</a>

<a href="#ui-components-features-themes">:top: back to UI.Components.Features.Themes</a>

</details>

<details>
<summary>
  <strong id="setthemecommandvalidator">
    SetThemeCommandValidator :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SetThemeCommandValidator` contains 1 members.
- 17 total lines of source code.
- Approximately 3 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/SetThemeCommandValidator.cs#L22' title='SetThemeCommandValidator.SetThemeCommandValidator()'>22</a> | 80 | 1 :heavy_check_mark: | 0 | 1 | 11 / 3 |

<a href="#SetThemeCommandValidator-class-diagram">:link: to `SetThemeCommandValidator` class diagram</a>

<a href="#ui-components-features-themes">:top: back to UI.Components.Features.Themes</a>

</details>

<details>
<summary>
  <strong id="setthemehandler">
    SetThemeHandler :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SetThemeHandler` contains 3 members.
- 43 total lines of source code.
- Approximately 8 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/SetThemeHandler.cs#L22' title='IValidator<SetThemeCommand> SetThemeHandler._validator'>22</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/SetThemeHandler.cs#L28' title='SetThemeHandler.SetThemeHandler(IValidator<SetThemeCommand> validator)'>28</a> | 88 | 1 :heavy_check_mark: | 0 | 3 | 10 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/SetThemeHandler.cs#L43' title='Result<Theme> SetThemeHandler.Handle(SetThemeCommand command)'>43</a> | 71 | 2 :heavy_check_mark: | 0 | 8 | 24 / 6 |

<a href="#SetThemeHandler-class-diagram">:link: to `SetThemeHandler` class diagram</a>

<a href="#ui-components-features-themes">:top: back to UI.Components.Features.Themes</a>

</details>

<details>
<summary>
  <strong id="theme">
    Theme :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Theme` contains 3 members.
- 20 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/Theme.cs#L30' title='Theme.Dark'>30</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 4 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/Theme.cs#L25' title='Theme.Light'>25</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 4 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/Theme.cs#L20' title='Theme.System'>20</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 3 / 0 |

<a href="#Theme-class-diagram">:link: to `Theme` class diagram</a>

<a href="#ui-components-features-themes">:top: back to UI.Components.Features.Themes</a>

</details>

<details>
<summary>
  <strong id="themeendpoints">
    ThemeEndpoints :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ThemeEndpoints` contains 5 members.
- 97 total lines of source code.
- Approximately 21 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/ThemeEndpoints.cs#L104' title='CookieOptions ThemeEndpoints.CreateCookieOptions()'>104</a> | 91 | 1 :heavy_check_mark: | 0 | 2 | 14 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/ThemeEndpoints.cs#L36' title='IEndpointRouteBuilder ThemeEndpoints.MapThemeEndpoints(IEndpointRouteBuilder endpoints)'>36</a> | 80 | 1 :heavy_check_mark: | 0 | 2 | 18 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/ThemeEndpoints.cs#L49' title='StatusCodeHttpResult ThemeEndpoints.MethodNotAllowed(HttpResponse response)'>49</a> | 93 | 1 :heavy_check_mark: | 0 | 3 | 6 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/ThemeEndpoints.cs#L28' title='string ThemeEndpoints.Path'>28</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/ThemeEndpoints.cs#L59' title='Task<Results<RedirectHttpResult, ProblemHttpResult>> ThemeEndpoints.SetThemeAsync(HttpContext context, IAntiforgery antiforgery, SetThemeHandler handler)'>59</a> | 59 | 5 :heavy_check_mark: | 0 | 15 | 45 / 13 |

<a href="#ThemeEndpoints-class-diagram">:link: to `ThemeEndpoints` class diagram</a>

<a href="#ui-components-features-themes">:top: back to UI.Components.Features.Themes</a>

</details>

<details>
<summary>
  <strong id="themeextensions">
    ThemeExtensions :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ThemeExtensions` contains 1 members.
- 44 total lines of source code.
- Approximately 4 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/ThemeExtensions.cs#L21' title='ThemeExtensions.ThemeExtensions(Theme theme)'>21</a> | 75 | 1 :heavy_check_mark: | 0 | 2 | 36 / 4 |

<a href="#ThemeExtensions-class-diagram">:link: to `ThemeExtensions` class diagram</a>

<a href="#ui-components-features-themes">:top: back to UI.Components.Features.Themes</a>

</details>

<details>
<summary>
  <strong id="themefeature">
    ThemeFeature :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ThemeFeature` contains 1 members.
- 21 total lines of source code.
- Approximately 4 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/src/UI/Components/Features/Themes/ThemeFeature.cs#L24' title='IServiceCollection ThemeFeature.AddThemeFeature(IServiceCollection services)'>24</a> | 87 | 1 :heavy_check_mark: | 0 | 2 | 15 / 4 |

<a href="#ThemeFeature-class-diagram">:link: to `ThemeFeature` class diagram</a>

<a href="#ui-components-features-themes">:top: back to UI.Components.Features.Themes</a>

</details>

</details>

<a href="#ui">:top: back to UI</a>

<div id='apphost-tests-integration'></div>

## AppHost.Tests.Integration :heavy_check_mark:

The *AppHost.Tests.Integration.csproj* project file contains:

- 1 namespaces.
- 3 named types.
- 141 total lines of source code.
- Approximately 47 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="apphost-tests-integration">
    AppHost.Tests.Integration :heavy_check_mark:
  </strong>
</summary>
<br>

The `AppHost.Tests.Integration` namespace contains 3 named types.

- 3 named types.
- 141 total lines of source code.
- Approximately 47 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="apphosttests">
    AppHostTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `AppHostTests` contains 5 members.
- 56 total lines of source code.
- Approximately 20 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/AppHost.Tests.Integration/AppHostTests.cs#L24' title='DistributedApplication? AppHostTests._application'>24</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/AppHost.Tests.Integration/AppHostTests.cs#L46' title='ValueTask AppHostTests.DisposeAsync()'>46</a> | 83 | 2 :heavy_check_mark: | 0 | 4 | 9 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/AppHost.Tests.Integration/AppHostTests.cs#L57' title='Task AppHostTests.GetRoot_WebAppResource_ReturnsOk()'>57</a> | 66 | 2 :heavy_check_mark: | 0 | 13 | 19 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/AppHost.Tests.Integration/AppHostTests.cs#L26' title='ValueTask AppHostTests.InitializeAsync()'>26</a> | 66 | 1 :heavy_check_mark: | 0 | 7 | 19 / 8 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/AppHost.Tests.Integration/AppHostTests.cs#L22' title='TimeSpan AppHostTests.s_startupTimeout'>22</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |

<a href="#AppHostTests-class-diagram">:link: to `AppHostTests` class diagram</a>

<a href="#apphost-tests-integration">:top: back to AppHost.Tests.Integration</a>

</details>

<details>
<summary>
  <strong id="launchprofiletests">
    LaunchProfileTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `LaunchProfileTests` contains 1 members.
- 24 total lines of source code.
- Approximately 8 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/AppHost.Tests.Integration/LaunchProfileTests.cs#L24' title='Task LaunchProfileTests.WebApp_AppHostLaunchProfile_UsesTheUIProfileOfTheSameName(string launchProfile, string[] expectedSchemes)'>24</a> | 67 | 1 :heavy_check_mark: | 0 | 6 | 21 / 8 |

<a href="#LaunchProfileTests-class-diagram">:link: to `LaunchProfileTests` class diagram</a>

<a href="#apphost-tests-integration">:top: back to AppHost.Tests.Integration</a>

</details>

<details>
<summary>
  <strong id="roleclaimtypeforwardingtests">
    RoleClaimTypeForwardingTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `RoleClaimTypeForwardingTests` contains 3 members.
- 52 total lines of source code.
- Approximately 19 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/AppHost.Tests.Integration/RoleClaimTypeForwardingTests.cs#L52' title='Task<Dictionary<string, string>> RoleClaimTypeForwardingTests.GetWebAppEnvironmentAsync(IDistributedApplicationTestingBuilder builder)'>52</a> | 62 | 1 :heavy_check_mark: | 0 | 8 | 20 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/AppHost.Tests.Integration/RoleClaimTypeForwardingTests.cs#L24' title='Task RoleClaimTypeForwardingTests.WebApp_RoleClaimTypeConfigured_ReceivesIt()'>24</a> | 76 | 1 :heavy_check_mark: | 0 | 6 | 14 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/AppHost.Tests.Integration/RoleClaimTypeForwardingTests.cs#L39' title='Task RoleClaimTypeForwardingTests.WebApp_RoleClaimTypeNotConfigured_KeepsItsOwnDefault()'>39</a> | 77 | 1 :heavy_check_mark: | 0 | 6 | 13 / 4 |

<a href="#RoleClaimTypeForwardingTests-class-diagram">:link: to `RoleClaimTypeForwardingTests` class diagram</a>

<a href="#apphost-tests-integration">:top: back to AppHost.Tests.Integration</a>

</details>

</details>

<a href="#apphost-tests-integration">:top: back to AppHost.Tests.Integration</a>

<div id='architecture-tests'></div>

## Architecture.Tests :warning:

The *Architecture.Tests.csproj* project file contains:

- 5 namespaces.
- 27 named types.
- 2,101 total lines of source code.
- Approximately 673 lines of executable code.
- The highest cyclomatic complexity is 9 :warning:.

<details>
<summary>
  <strong id="architecture-tests-fixtures-features-alpha">
    Architecture.Tests.Fixtures.Features.Alpha :question:
  </strong>
</summary>
<br>

The `Architecture.Tests.Fixtures.Features.Alpha` namespace contains 1 named types.

- 1 named types.
- 14 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

<details>
<summary>
  <strong id="alphacomponent">
    AlphaComponent :question:
  </strong>
</summary>
<br>

- The `AlphaComponent` contains 0 members.
- 3 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#AlphaComponent-class-diagram">:link: to `AlphaComponent` class diagram</a>

<a href="#architecture-tests-fixtures-features-alpha">:top: back to Architecture.Tests.Fixtures.Features.Alpha</a>

</details>

</details>

<details>
<summary>
  <strong id="architecture-tests-fixtures-features-beta">
    Architecture.Tests.Fixtures.Features.Beta :heavy_check_mark:
  </strong>
</summary>
<br>

The `Architecture.Tests.Fixtures.Features.Beta` namespace contains 1 named types.

- 1 named types.
- 7 total lines of source code.
- Approximately 1 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

<details>
<summary>
  <strong id="betacomponent">
    BetaComponent :heavy_check_mark:
  </strong>
</summary>
<br>

- The `BetaComponent` contains 1 members.
- 4 total lines of source code.
- Approximately 1 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Fixtures/Features/Beta/BetaComponent.cs#L16' title='AlphaComponent BetaComponent.Alpha'>16</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |

<a href="#BetaComponent-class-diagram">:link: to `BetaComponent` class diagram</a>

<a href="#architecture-tests-fixtures-features-beta">:top: back to Architecture.Tests.Fixtures.Features.Beta</a>

</details>

</details>

<details>
<summary>
  <strong id="architecture-tests-rules">
    Architecture.Tests.Rules :warning:
  </strong>
</summary>
<br>

The `Architecture.Tests.Rules` namespace contains 13 named types.

- 13 named types.
- 957 total lines of source code.
- Approximately 328 lines of executable code.
- The highest cyclomatic complexity is 9 :warning:.

<details>
<summary>
  <strong id="pnpmyaml-">
    PnpmYaml. :question:
  </strong>
</summary>
<br>

- The `PnpmYaml.` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#PnpmYaml.-class-diagram">:link: to `PnpmYaml.` class diagram</a>

<a href="#architecture-tests-rules">:top: back to Architecture.Tests.Rules</a>

</details>

<details>
<summary>
  <strong id="pnpmyaml">
    PnpmYaml :warning:
  </strong>
</summary>
<br>

- The `PnpmYaml` contains 14 members.
- 263 total lines of source code.
- Approximately 97 lines of executable code.
- The highest cyclomatic complexity is 9 :warning:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L17' title='IReadOnlyList<YamlLine> PnpmYaml._lines'>17</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L19' title='PnpmYaml.PnpmYaml(IReadOnlyList<YamlLine> lines)'>19</a> | 96 | 1 :heavy_check_mark: | 0 | 2 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L162' title='List<YamlLine> PnpmYaml.ChildLines(IReadOnlyList<YamlLine> scope)'>162</a> | 72 | 2 :heavy_check_mark: | 0 | 4 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L120' title='YamlNode? PnpmYaml.FindChild(IReadOnlyList<YamlLine> scope, string key)'>120</a> | 53 | 9 :warning: | 0 | 7 | 41 / 18 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L76' title='IReadOnlyDictionary<string, string> PnpmYaml.FindMapping(params string[] path)'>76</a> | 61 | 5 :heavy_check_mark: | 0 | 11 | 24 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L100' title='YamlNode? PnpmYaml.FindNode(string[] path)'>100</a> | 67 | 3 :heavy_check_mark: | 0 | 5 | 19 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L45' title='string? PnpmYaml.FindScalar(params string[] path)'>45</a> | 84 | 2 :heavy_check_mark: | 0 | 3 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L53' title='IReadOnlyList<string> PnpmYaml.FindSequence(params string[] path)'>53</a> | 65 | 4 :heavy_check_mark: | 0 | 6 | 22 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L174' title='int PnpmYaml.IndexOf(IReadOnlyList<YamlLine> scope, YamlLine target)'>174</a> | 75 | 3 :heavy_check_mark: | 0 | 5 | 12 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L24' title='PnpmYaml PnpmYaml.Parse(string? content)'>24</a> | 65 | 5 :heavy_check_mark: | 0 | 4 | 19 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L221' title='string[] PnpmYaml.SplitFlow(string content)'>221</a> | 94 | 1 :heavy_check_mark: | 0 | 1 | 5 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L188' title='(string Key, string Value) PnpmYaml.SplitKey(string text)'>188</a> | 58 | 8 :warning: | 0 | 5 | 33 / 13 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L227' title='string PnpmYaml.StripComment(string line)'>227</a> | 59 | 8 :warning: | 0 | 4 | 30 / 12 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L258' title='string PnpmYaml.Unquote(string value)'>258</a> | 71 | 6 :heavy_check_mark: | 0 | 3 | 12 / 4 |

<a href="#PnpmYaml-class-diagram">:link: to `PnpmYaml` class diagram</a>

<a href="#architecture-tests-rules">:top: back to Architecture.Tests.Rules</a>

</details>

<details>
<summary>
  <strong id="pnpmyamltests">
    PnpmYamlTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `PnpmYamlTests` contains 4 members.
- 93 total lines of source code.
- Approximately 48 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYamlTests.cs#L33' title='void PnpmYamlTests.FindMapping_BlockOrFlowStyle_ReturnsUnquotedPairs(string yaml)'>33</a> | 69 | 1 :heavy_check_mark: | 0 | 5 | 16 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYamlTests.cs#L89' title='void PnpmYamlTests.FindNodes_MissingPath_ReturnNothing(string yaml)'>89</a> | 64 | 1 :heavy_check_mark: | 0 | 7 | 19 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYamlTests.cs#L48' title='void PnpmYamlTests.FindScalar_NestedLockfileImporter_ReturnsOnlyThatImportersValue()'>48</a> | 53 | 1 :heavy_check_mark: | 0 | 5 | 37 / 25 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYamlTests.cs#L18' title='void PnpmYamlTests.FindSequence_BlockOrFlowStyle_ReturnsUnquotedItems(string yaml)'>18</a> | 71 | 1 :heavy_check_mark: | 0 | 5 | 15 / 6 |

<a href="#PnpmYamlTests-class-diagram">:link: to `PnpmYamlTests` class diagram</a>

<a href="#architecture-tests-rules">:top: back to Architecture.Tests.Rules</a>

</details>

<details>
<summary>
  <strong id="projectreferencerule">
    ProjectReferenceRule :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ProjectReferenceRule` contains 3 members.
- 38 total lines of source code.
- Approximately 14 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/ProjectReferenceRule.cs#L16' title='IReadOnlyList<string> ProjectReferenceRule.FindForbiddenProjectReferences(Assembly assembly, IReadOnlySet<string> allowed)'>16</a> | 69 | 4 :heavy_check_mark: | 0 | 5 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/ProjectReferenceRule.cs#L28' title='HashSet<string> ProjectReferenceRule.FindProjectAssemblyNames()'>28</a> | 76 | 1 :heavy_check_mark: | 0 | 2 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/ProjectReferenceRule.cs#L38' title='string ProjectReferenceRule.FindRepositoryRoot()'>38</a> | 75 | 5 :heavy_check_mark: | 0 | 5 | 13 / 4 |

<a href="#ProjectReferenceRule-class-diagram">:link: to `ProjectReferenceRule` class diagram</a>

<a href="#architecture-tests-rules">:top: back to Architecture.Tests.Rules</a>

</details>

<details>
<summary>
  <strong id="projectreferenceruletests">
    ProjectReferenceRuleTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ProjectReferenceRuleTests` contains 2 members.
- 34 total lines of source code.
- Approximately 9 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/ProjectReferenceRuleTests.cs#L37' title='void ProjectReferenceRuleTests.FindForbiddenProjectReferences_AssemblyHasNoDisallowedReferences_ReturnsEmpty()'>37</a> | 78 | 1 :heavy_check_mark: | 0 | 6 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/ProjectReferenceRuleTests.cs#L19' title='void ProjectReferenceRuleTests.FindForbiddenProjectReferences_AssemblyReferencesDisallowedProject_ReturnsItsName()'>19</a> | 73 | 1 :heavy_check_mark: | 0 | 6 | 17 / 5 |

<a href="#ProjectReferenceRuleTests-class-diagram">:link: to `ProjectReferenceRuleTests` class diagram</a>

<a href="#architecture-tests-rules">:top: back to Architecture.Tests.Rules</a>

</details>

<details>
<summary>
  <strong id="shareddependencyrule">
    SharedDependencyRule :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SharedDependencyRule` contains 1 members.
- 17 total lines of source code.
- Approximately 2 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/SharedDependencyRule.cs#L16' title='IReadOnlyList<string> SharedDependencyRule.FindFeatureDependencies(Assembly assembly, string sharedNamespace, string featuresNamespace)'>16</a> | 85 | 2 :heavy_check_mark: | 0 | 6 | 14 / 2 |

<a href="#SharedDependencyRule-class-diagram">:link: to `SharedDependencyRule` class diagram</a>

<a href="#architecture-tests-rules">:top: back to Architecture.Tests.Rules</a>

</details>

<details>
<summary>
  <strong id="shareddependencyruletests">
    SharedDependencyRuleTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SharedDependencyRuleTests` contains 3 members.
- 23 total lines of source code.
- Approximately 6 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/SharedDependencyRuleTests.cs#L22' title='void SharedDependencyRuleTests.FindFeatureDependencies_SharedWidgetReferencesAlpha_ReturnsOnlySharedWidget()'>22</a> | 75 | 1 :heavy_check_mark: | 0 | 6 | 17 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/SharedDependencyRuleTests.cs#L19' title='string SharedDependencyRuleTests.FixturesFeaturesNamespace'>19</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/SharedDependencyRuleTests.cs#L18' title='string SharedDependencyRuleTests.FixturesSharedNamespace'>18</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#SharedDependencyRuleTests-class-diagram">:link: to `SharedDependencyRuleTests` class diagram</a>

<a href="#architecture-tests-rules">:top: back to Architecture.Tests.Rules</a>

</details>

<details>
<summary>
  <strong id="slicedependencyrule">
    SliceDependencyRule :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SliceDependencyRule` contains 2 members.
- 48 total lines of source code.
- Approximately 16 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/SliceDependencyRule.cs#L29' title='IReadOnlyList<string> SliceDependencyRule.FindCrossSliceDependencies(Assembly assembly, string featuresNamespace)'>29</a> | 62 | 4 :heavy_check_mark: | 0 | 5 | 32 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/SliceDependencyRule.cs#L16' title='IReadOnlyList<string> SliceDependencyRule.FindSliceNames(Assembly assembly, string featuresNamespace)'>16</a> | 73 | 1 :heavy_check_mark: | 0 | 5 | 12 / 5 |

<a href="#SliceDependencyRule-class-diagram">:link: to `SliceDependencyRule` class diagram</a>

<a href="#architecture-tests-rules">:top: back to Architecture.Tests.Rules</a>

</details>

<details>
<summary>
  <strong id="slicedependencyruletests">
    SliceDependencyRuleTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SliceDependencyRuleTests` contains 3 members.
- 31 total lines of source code.
- Approximately 7 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/SliceDependencyRuleTests.cs#L34' title='void SliceDependencyRuleTests.FindCrossSliceDependencies_BetaReferencesAlpha_ReturnsOnlyBetaComponent()'>34</a> | 80 | 1 :heavy_check_mark: | 0 | 6 | 13 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/SliceDependencyRuleTests.cs#L21' title='void SliceDependencyRuleTests.FindSliceNames_FixtureAssembly_ReturnsAlphaAndBeta()'>21</a> | 79 | 1 :heavy_check_mark: | 0 | 6 | 12 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/SliceDependencyRuleTests.cs#L18' title='string SliceDependencyRuleTests.FixturesFeaturesNamespace'>18</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#SliceDependencyRuleTests-class-diagram">:link: to `SliceDependencyRuleTests` class diagram</a>

<a href="#architecture-tests-rules">:top: back to Architecture.Tests.Rules</a>

</details>

<details>
<summary>
  <strong id="windowspathrule">
    WindowsPathRule :heavy_check_mark:
  </strong>
</summary>
<br>

- The `WindowsPathRule` contains 12 members.
- 137 total lines of source code.
- Approximately 45 lines of executable code.
- The highest cyclomatic complexity is 6 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRule.cs#L122' title='IEnumerable<string> WindowsPathRule.CaseCollisions(IEnumerable<string> paths)'>122</a> | 61 | 4 :heavy_check_mark: | 0 | 5 | 26 / 12 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRule.cs#L24' title='int WindowsPathRule.CloneRootBudget'>24</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRule.cs#L147' title='string WindowsPathRule.Describe(char c)'>147</a> | 91 | 2 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRule.cs#L71' title='IEnumerable<string> WindowsPathRule.DirectoryLengthViolations(IEnumerable<string> paths)'>71</a> | 65 | 5 :heavy_check_mark: | 0 | 5 | 25 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRule.cs#L47' title='IReadOnlyList<string> WindowsPathRule.FindViolations(IEnumerable<string> paths)'>47</a> | 65 | 3 :heavy_check_mark: | 0 | 4 | 21 / 9 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRule.cs#L31' title='int WindowsPathRule.MaxDirectoryPathLength'>31</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRule.cs#L19' title='int WindowsPathRule.MaxPathLength'>19</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRule.cs#L33' title='int WindowsPathRule.MaxTrackedDirectoryLength'>33</a> | 87 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRule.cs#L26' title='int WindowsPathRule.MaxTrackedPathLength'>26</a> | 87 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRule.cs#L95' title='IEnumerable<string> WindowsPathRule.NameViolations(string path)'>95</a> | 63 | 6 :heavy_check_mark: | 0 | 4 | 24 / 9 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRule.cs#L44' title='SearchValues<char> WindowsPathRule.s_forbidden'>44</a> | 82 | 0 :heavy_check_mark: | 0 | 2 | 1 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRule.cs#L38' title='HashSet<string> WindowsPathRule.s_reservedNames'>38</a> | 78 | 0 :heavy_check_mark: | 0 | 2 | 3 / 2 |

<a href="#WindowsPathRule-class-diagram">:link: to `WindowsPathRule` class diagram</a>

<a href="#architecture-tests-rules">:top: back to Architecture.Tests.Rules</a>

</details>

<details>
<summary>
  <strong id="windowspathruletests">
    WindowsPathRuleTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `WindowsPathRuleTests` contains 14 members.
- 211 total lines of source code.
- Approximately 84 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRuleTests.cs#L213' title='void WindowsPathRuleTests.FindViolations_DistinctPaths_AreNotReported()'>213</a> | 84 | 1 :heavy_check_mark: | 0 | 3 | 10 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRuleTests.cs#L193' title='void WindowsPathRuleTests.FindViolations_FileAndFolderDifferingOnlyInCase_AreReported()'>193</a> | 86 | 1 :heavy_check_mark: | 0 | 3 | 9 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRuleTests.cs#L173' title='void WindowsPathRuleTests.FindViolations_FilesDifferingOnlyInCase_AreReported()'>173</a> | 85 | 1 :heavy_check_mark: | 0 | 3 | 9 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRuleTests.cs#L127' title='void WindowsPathRuleTests.FindViolations_FolderAtTrackedDirectoryLimit_IsNotReported()'>127</a> | 72 | 1 :heavy_check_mark: | 0 | 3 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRuleTests.cs#L142' title='void WindowsPathRuleTests.FindViolations_FolderOverTrackedDirectoryLimit_IsReported()'>142</a> | 70 | 1 :heavy_check_mark: | 0 | 4 | 16 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRuleTests.cs#L159' title='void WindowsPathRuleTests.FindViolations_FolderOverTrackedDirectoryLimitHoldingSeveralFiles_IsReportedOnce()'>159</a> | 77 | 1 :heavy_check_mark: | 0 | 3 | 13 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRuleTests.cs#L183' title='void WindowsPathRuleTests.FindViolations_FoldersDifferingOnlyInCase_AreReported()'>183</a> | 86 | 1 :heavy_check_mark: | 0 | 3 | 9 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRuleTests.cs#L27' title='void WindowsPathRuleTests.FindViolations_ForbiddenCharacter_IsReported(string path)'>27</a> | 62 | 1 :heavy_check_mark: | 0 | 4 | 21 / 14 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRuleTests.cs#L41' title='void WindowsPathRuleTests.FindViolations_NameEndingInDotOrSpace_IsReported(string path)'>41</a> | 72 | 1 :heavy_check_mark: | 0 | 4 | 13 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRuleTests.cs#L89' title='void WindowsPathRuleTests.FindViolations_NameWindowsAllows_IsNotReported(string path)'>89</a> | 61 | 1 :heavy_check_mark: | 0 | 4 | 22 / 15 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRuleTests.cs#L203' title='void WindowsPathRuleTests.FindViolations_NonAsciiNamesDifferingOnlyInCase_AreReported()'>203</a> | 86 | 1 :heavy_check_mark: | 0 | 3 | 9 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRuleTests.cs#L99' title='void WindowsPathRuleTests.FindViolations_PathAtTrackedPathLimit_IsNotReported()'>99</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRuleTests.cs#L113' title='void WindowsPathRuleTests.FindViolations_PathOverTrackedPathLimit_IsReported()'>113</a> | 79 | 1 :heavy_check_mark: | 0 | 3 | 13 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/WindowsPathRuleTests.cs#L66' title='void WindowsPathRuleTests.FindViolations_ReservedDeviceName_IsReported(string path)'>66</a> | 58 | 2 :heavy_check_mark: | 0 | 4 | 24 / 18 |

<a href="#WindowsPathRuleTests-class-diagram">:link: to `WindowsPathRuleTests` class diagram</a>

<a href="#architecture-tests-rules">:top: back to Architecture.Tests.Rules</a>

</details>

<details>
<summary>
  <strong id="pnpmyaml-yamlline">
    PnpmYaml.YamlLine :heavy_check_mark:
  </strong>
</summary>
<br>

- The `PnpmYaml.YamlLine` contains 3 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L271' title='YamlLine.YamlLine(int Indent, string Text)'>271</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L271' title='int YamlLine.Indent'>271</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Rules/PnpmYaml.cs#L271' title='string YamlLine.Text'>271</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |

<a href="#PnpmYaml.YamlLine-class-diagram">:link: to `PnpmYaml.YamlLine` class diagram</a>

<a href="#architecture-tests-rules">:top: back to Architecture.Tests.Rules</a>

</details>

<details>
<summary>
  <strong id="pnpmyaml-yamlnode">
    PnpmYaml.YamlNode :question:
  </strong>
</summary>
<br>

- The `PnpmYaml.YamlNode` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#PnpmYaml.YamlNode-class-diagram">:link: to `PnpmYaml.YamlNode` class diagram</a>

<a href="#architecture-tests-rules">:top: back to Architecture.Tests.Rules</a>

</details>

</details>

<details>
<summary>
  <strong id="architecture-tests-fixtures-shared">
    Architecture.Tests.Fixtures.Shared :heavy_check_mark:
  </strong>
</summary>
<br>

The `Architecture.Tests.Fixtures.Shared` namespace contains 1 named types.

- 1 named types.
- 7 total lines of source code.
- Approximately 1 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

<details>
<summary>
  <strong id="sharedwidget">
    SharedWidget :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SharedWidget` contains 1 members.
- 4 total lines of source code.
- Approximately 1 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/Fixtures/Shared/SharedWidget.cs#L16' title='AlphaComponent SharedWidget.Alpha'>16</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |

<a href="#SharedWidget-class-diagram">:link: to `SharedWidget` class diagram</a>

<a href="#architecture-tests-fixtures-shared">:top: back to Architecture.Tests.Fixtures.Shared</a>

</details>

</details>

<details>
<summary>
  <strong id="architecture-tests">
    Architecture.Tests :warning:
  </strong>
</summary>
<br>

The `Architecture.Tests` namespace contains 11 named types.

- 11 named types.
- 1,116 total lines of source code.
- Approximately 343 lines of executable code.
- The highest cyclomatic complexity is 8 :warning:.

<details>
<summary>
  <strong id="adrlinktests">
    AdrLinkTests :warning:
  </strong>
</summary>
<br>

- The `AdrLinkTests` contains 16 members.
- 198 total lines of source code.
- Approximately 72 lines of executable code.
- The highest cyclomatic complexity is 8 :warning:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L22' title='string AdrLinkTests.AdrDirectory'>22</a> | 88 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L209' title='Regex AdrLinkTests.AdrFileNamePattern()'>209</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L212' title='Regex AdrLinkTests.AdrNumberPattern()'>212</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L199' title='Regex AdrLinkTests.AdrPathPattern()'>199</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L174' title='IEnumerable<string> AdrLinkTests.EnumerateScannedFiles(string directory)'>174</a> | 68 | 6 :heavy_check_mark: | 0 | 3 | 23 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L151' title='List<string> AdrLinkTests.FindUnresolvedAdrLinks(string linkingDirectory, string markdown)'>151</a> | 61 | 8 :warning: | 0 | 6 | 24 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L104' title='void AdrLinkTests.FindUnresolvedAdrLinks_LinkToAMissingRecord_IsReported(string linkingDirectory, string markdown)'>104</a> | 70 | 1 :heavy_check_mark: | 0 | 4 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L119' title='void AdrLinkTests.FindUnresolvedAdrLinks_LinkToARecord_IsNotReported(string linkingDirectory, string markdown)'>119</a> | 71 | 1 :heavy_check_mark: | 0 | 4 | 14 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L130' title='void AdrLinkTests.MarkdownFiles_RelativeAdrLinks_ResolveFromTheLinkingFile()'>130</a> | 70 | 3 :heavy_check_mark: | 0 | 4 | 19 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L206' title='Regex AdrLinkTests.RelativeAdrLinkPattern()'>206</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 3 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L37' title='void AdrLinkTests.RepositoryFiles_AdrFileLinks_ResolveToARecord()'>37</a> | 62 | 5 :heavy_check_mark: | 0 | 6 | 28 / 10 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L20' title='string AdrLinkTests.RepositoryRoot'>20</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L31' title='HashSet<string> AdrLinkTests.s_scannedExtensions'>31</a> | 87 | 0 :heavy_check_mark: | 0 | 2 | 3 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L26' title='HashSet<string> AdrLinkTests.s_skippedDirectories'>26</a> | 83 | 0 :heavy_check_mark: | 0 | 2 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L202' title='Regex AdrLinkTests.SiblingAdrLinkPattern()'>202</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AdrLinkTests.cs#L66' title='void AdrLinkTests.SourceAndTests_AdrNumbersCited_HaveARecord()'>66</a> | 59 | 5 :heavy_check_mark: | 0 | 9 | 32 / 13 |

<a href="#AdrLinkTests-class-diagram">:link: to `AdrLinkTests` class diagram</a>

<a href="#architecture-tests">:top: back to Architecture.Tests</a>

</details>

<details>
<summary>
  <strong id="aspireconfigtests">
    AspireConfigTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `AspireConfigTests` contains 2 members.
- 34 total lines of source code.
- Approximately 8 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AspireConfigTests.cs#L33' title='void AspireConfigTests.AspireConfigJson_AppHostFolder_DoesNotExist()'>33</a> | 75 | 1 :heavy_check_mark: | 0 | 3 | 15 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/AspireConfigTests.cs#L17' title='void AspireConfigTests.AspireConfigJson_RepositoryRoot_Exists()'>17</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 15 / 4 |

<a href="#AspireConfigTests-class-diagram">:link: to `AspireConfigTests` class diagram</a>

<a href="#architecture-tests">:top: back to Architecture.Tests</a>

</details>

<details>
<summary>
  <strong id="centralpackagemanagementtests">
    CentralPackageManagementTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `CentralPackageManagementTests` contains 9 members.
- 99 total lines of source code.
- Approximately 36 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/CentralPackageManagementTests.cs#L81' title='void CentralPackageManagementTests.AppHostCsproj_AspireCliInvocationMode_IsDnxPinned()'>81</a> | 67 | 1 :heavy_check_mark: | 0 | 5 | 17 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/CentralPackageManagementTests.cs#L65' title='void CentralPackageManagementTests.AppHostCsproj_Sdk_IsMicrosoftNetSdk()'>65</a> | 71 | 1 :heavy_check_mark: | 0 | 5 | 15 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/CentralPackageManagementTests.cs#L26' title='Regex CentralPackageManagementTests.AspireHostingAppHostVersionPattern()'>26</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/CentralPackageManagementTests.cs#L29' title='Regex CentralPackageManagementTests.AspireHostingDotnetVersionPattern()'>29</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/CentralPackageManagementTests.cs#L99' title='void CentralPackageManagementTests.DirectoryPackagesProps_AspireHostingDotnetVersion_MatchesAspireHostingAppHostVersion()'>99</a> | 68 | 1 :heavy_check_mark: | 0 | 5 | 17 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/CentralPackageManagementTests.cs#L49' title='void CentralPackageManagementTests.DirectoryPackagesProps_PackageVersions_ExcludeResilienceAndServiceDiscovery()'>49</a> | 74 | 2 :heavy_check_mark: | 0 | 3 | 15 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/CentralPackageManagementTests.cs#L23' title='Regex CentralPackageManagementTests.ProjectSdkPattern()'>23</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/CentralPackageManagementTests.cs#L32' title='void CentralPackageManagementTests.SourceProjectFiles_PackageReferences_HaveNoVersionAttribute()'>32</a> | 72 | 1 :heavy_check_mark: | 0 | 4 | 16 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/CentralPackageManagementTests.cs#L20' title='Regex CentralPackageManagementTests.VersionedPackageReferencePattern()'>20</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |

<a href="#CentralPackageManagementTests-class-diagram">:link: to `CentralPackageManagementTests` class diagram</a>

<a href="#architecture-tests">:top: back to Architecture.Tests</a>

</details>

<details>
<summary>
  <strong id="domaintests">
    DomainTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `DomainTests` contains 1 members.
- 23 total lines of source code.
- Approximately 7 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/DomainTests.cs#L21' title='void DomainTests.DomainTypes_ForbiddenDependency_HaveNoDependencyOnIt(string forbiddenNamespace)'>21</a> | 70 | 1 :heavy_check_mark: | 0 | 6 | 20 / 7 |

<a href="#DomainTests-class-diagram">:link: to `DomainTests` class diagram</a>

<a href="#architecture-tests">:top: back to Architecture.Tests</a>

</details>

<details>
<summary>
  <strong id="pnpmworkspacetests">
    PnpmWorkspaceTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `PnpmWorkspaceTests` contains 13 members.
- 139 total lines of source code.
- Approximately 36 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/PnpmWorkspaceTests.cs#L117' title='string PnpmWorkspaceTests.NormalizePath(string path)'>117</a> | 92 | 1 :heavy_check_mark: | 0 | 1 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/PnpmWorkspaceTests.cs#L144' title='Version PnpmWorkspaceTests.ParseVersion(string text)'>144</a> | 81 | 2 :heavy_check_mark: | 0 | 4 | 11 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/PnpmWorkspaceTests.cs#L72' title='void PnpmWorkspaceTests.PnpmLockYaml_UiImporterTailwindCli_SpecifierMatchesPackageJson()'>72</a> | 73 | 1 :heavy_check_mark: | 0 | 4 | 14 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/PnpmWorkspaceTests.cs#L87' title='void PnpmWorkspaceTests.PnpmLockYaml_UiImporterTailwindCli_VersionSatisfiesPackageJsonRange()'>87</a> | 71 | 1 :heavy_check_mark: | 0 | 4 | 16 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/PnpmWorkspaceTests.cs#L42' title='void PnpmWorkspaceTests.PnpmWorkspaceYaml_AllowBuilds_DecidesParcelWatcher()'>42</a> | 72 | 1 :heavy_check_mark: | 0 | 4 | 15 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/PnpmWorkspaceTests.cs#L28' title='void PnpmWorkspaceTests.PnpmWorkspaceYaml_Packages_IncludesUiProject()'>28</a> | 78 | 1 :heavy_check_mark: | 0 | 4 | 13 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/PnpmWorkspaceTests.cs#L58' title='void PnpmWorkspaceTests.PnpmWorkspaceYaml_VerifyDepsBeforeRun_IsError()'>58</a> | 78 | 1 :heavy_check_mark: | 0 | 4 | 13 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/PnpmWorkspaceTests.cs#L108' title='string PnpmWorkspaceTests.ReadUiTailwindCliRange()'>108</a> | 81 | 2 :heavy_check_mark: | 0 | 4 | 8 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/PnpmWorkspaceTests.cs#L103' title='PnpmYaml PnpmWorkspaceTests.ReadYaml(string fileName)'>103</a> | 96 | 1 :heavy_check_mark: | 0 | 2 | 4 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/PnpmWorkspaceTests.cs#L25' title='string PnpmWorkspaceTests.RepositoryRoot'>25</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/PnpmWorkspaceTests.cs#L123' title='bool PnpmWorkspaceTests.Satisfies(string lockedVersion, string range)'>123</a> | 64 | 5 :heavy_check_mark: | 0 | 6 | 21 / 8 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/PnpmWorkspaceTests.cs#L23' title='string PnpmWorkspaceTests.TailwindCli'>23</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/PnpmWorkspaceTests.cs#L21' title='string PnpmWorkspaceTests.UiImporter'>21</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#PnpmWorkspaceTests-class-diagram">:link: to `PnpmWorkspaceTests` class diagram</a>

<a href="#architecture-tests">:top: back to Architecture.Tests</a>

</details>

<details>
<summary>
  <strong id="releasedomaintermtests">
    ReleaseDomainTermTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ReleaseDomainTermTests` contains 1 members.
- 25 total lines of source code.
- Approximately 4 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/ReleaseDomainTermTests.cs#L18' title='void ReleaseDomainTermTests.ContextMarkdown_ReleaseTerm_IsDefined()'>18</a> | 74 | 1 :heavy_check_mark: | 0 | 3 | 22 / 4 |

<a href="#ReleaseDomainTermTests-class-diagram">:link: to `ReleaseDomainTermTests` class diagram</a>

<a href="#architecture-tests">:top: back to Architecture.Tests</a>

</details>

<details>
<summary>
  <strong id="servicedefaultstests">
    ServiceDefaultsTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ServiceDefaultsTests` contains 1 members.
- 18 total lines of source code.
- Approximately 4 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/ServiceDefaultsTests.cs#L21' title='void ServiceDefaultsTests.ServiceDefaultsAssembly_ReferencedAssemblies_HasNoProjectReference()'>21</a> | 77 | 1 :heavy_check_mark: | 0 | 6 | 15 / 4 |

<a href="#ServiceDefaultsTests-class-diagram">:link: to `ServiceDefaultsTests` class diagram</a>

<a href="#architecture-tests">:top: back to Architecture.Tests</a>

</details>

<details>
<summary>
  <strong id="targetframeworktests">
    TargetFrameworkTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `TargetFrameworkTests` contains 12 members.
- 166 total lines of source code.
- Approximately 64 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/TargetFrameworkTests.cs#L33' title='string[] TargetFrameworkTests._buildFilePatterns'>33</a> | 89 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/TargetFrameworkTests.cs#L31' title='string TargetFrameworkTests._scriptsFolder'>31</a> | 91 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/TargetFrameworkTests.cs#L35' title='string[] TargetFrameworkTests._skippedFolders'>35</a> | 89 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/TargetFrameworkTests.cs#L165' title='IEnumerable<string> TargetFrameworkTests.BuildFiles(string repositoryRoot)'>165</a> | 62 | 1 :heavy_check_mark: | 0 | 2 | 20 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/TargetFrameworkTests.cs#L79' title='void TargetFrameworkTests.BuildFiles_LangVersion_IsNotSet()'>79</a> | 71 | 1 :heavy_check_mark: | 0 | 4 | 16 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/TargetFrameworkTests.cs#L38' title='void TargetFrameworkTests.DirectoryBuildProps_TargetFramework_IsNet11()'>38</a> | 62 | 1 :heavy_check_mark: | 0 | 6 | 20 / 11 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/TargetFrameworkTests.cs#L29' title='string TargetFrameworkTests.ExpectedTargetFramework'>29</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/TargetFrameworkTests.cs#L96' title='void TargetFrameworkTests.FileBasedApps_FrameworkAndLangVersion_AreNotSet()'>96</a> | 56 | 2 :heavy_check_mark: | 0 | 7 | 39 / 17 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/TargetFrameworkTests.cs#L139' title='void TargetFrameworkTests.GlobalJson_SdkMajor_MatchesTargetFramework()'>139</a> | 71 | 2 :heavy_check_mark: | 0 | 4 | 15 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/TargetFrameworkTests.cs#L135' title='bool TargetFrameworkTests.IsSiblingFileName(string target)'>135</a> | 89 | 2 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/TargetFrameworkTests.cs#L59' title='void TargetFrameworkTests.ProjectFiles_TargetFramework_IsNotOverridden()'>59</a> | 66 | 1 :heavy_check_mark: | 0 | 4 | 19 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/TargetFrameworkTests.cs#L155' title='void TargetFrameworkTests.TestAssembly_TargetFrameworkName_IsNet11()'>155</a> | 87 | 1 :heavy_check_mark: | 0 | 3 | 10 / 2 |

<a href="#TargetFrameworkTests-class-diagram">:link: to `TargetFrameworkTests` class diagram</a>

<a href="#architecture-tests">:top: back to Architecture.Tests</a>

</details>

<details>
<summary>
  <strong id="uirestyletests">
    UiRestyleTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `UiRestyleTests` contains 18 members.
- 209 total lines of source code.
- Approximately 63 lines of executable code.
- The highest cyclomatic complexity is 3 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L224' title='Regex UiRestyleTests.DarkTextClassPattern()'>224</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 5 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L140' title='void UiRestyleTests.DarkTextClassPattern_HoverDarkTextWhite_IsNotTreatedAsARestingDarkTextClass()'>140</a> | 79 | 1 :heavy_check_mark: | 0 | 3 | 14 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L155' title='void UiRestyleTests.DarkTextClassPattern_PlainDarkTextWhite_IsTreatedAsARestingDarkTextClass()'>155</a> | 81 | 1 :heavy_check_mark: | 0 | 3 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L184' title='string UiRestyleTests.EnclosingString(string markup, int index)'>184</a> | 77 | 2 :heavy_check_mark: | 0 | 3 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L194' title='IEnumerable<string> UiRestyleTests.FindRazorFiles()'>194</a> | 75 | 1 :heavy_check_mark: | 0 | 2 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L205' title='bool UiRestyleTests.IsTooFaintForItsTheme(string variants, int shade, bool hasOpacity)'>205</a> | 89 | 3 :heavy_check_mark: | 0 | 1 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L117' title='void UiRestyleTests.RazorFile_ClassStringsWithLightSlateText_AlsoCarryADarkTextClass(string repositoryRelativePath)'>117</a> | 67 | 1 :heavy_check_mark: | 0 | 8 | 23 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L89' title='void UiRestyleTests.RazorFile_ClassStringsWithTheAccentFocusRing_AlsoCarryItsDarkCounterpart(string repositoryRelativePath)'>89</a> | 63 | 3 :heavy_check_mark: | 0 | 5 | 27 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L30' title='void UiRestyleTests.RazorFile_Markup_DoesNotUseGrayOrBlueUtilityClasses(string repositoryRelativePath)'>30</a> | 75 | 1 :heavy_check_mark: | 0 | 4 | 15 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L46' title='void UiRestyleTests.RazorFile_Markup_DoesNotUseSlateSurfaceClassesExceptThePaletteMenu(string repositoryRelativePath)'>46</a> | 72 | 1 :heavy_check_mark: | 0 | 8 | 17 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L64' title='void UiRestyleTests.RazorFile_Markup_DoesNotUseSlateTextTooFaintForItsTheme(string repositoryRelativePath)'>64</a> | 69 | 1 :heavy_check_mark: | 0 | 8 | 24 / 6 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L21' title='TheoryData<string> UiRestyleTests.RazorFiles'>21</a> | 100 | 2 :heavy_check_mark: | 0 | 3 | 1 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L25' title='TheoryData<string> UiRestyleTests.RazorFilesExceptThePaletteMenu'>25</a> | 87 | 2 :heavy_check_mark: | 0 | 3 | 4 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L191' title='string UiRestyleTests.ReadMarkup(string repositoryRelativePath)'>191</a> | 97 | 1 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L19' title='string UiRestyleTests.RepositoryRoot'>19</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L213' title='Regex UiRestyleTests.SlateSurfaceClassPattern()'>213</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L218' title='Regex UiRestyleTests.SlateTextClassPattern()'>218</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 4 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiRestyleTests.cs#L168' title='void UiRestyleTests.SlateTextClassPattern_DarkDataOpenBracketVariant_CapturesDarkInTheVariantChain()'>168</a> | 75 | 1 :heavy_check_mark: | 0 | 4 | 15 / 4 |

<a href="#UiRestyleTests-class-diagram">:link: to `UiRestyleTests` class diagram</a>

<a href="#architecture-tests">:top: back to Architecture.Tests</a>

</details>

<details>
<summary>
  <strong id="uitests">
    UiTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `UiTests` contains 6 members.
- 133 total lines of source code.
- Approximately 37 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiTests.cs#L73' title='void UiTests.UiAssembly_Auth0Sdk_IsOnlyDependedOnByTheAuthenticationSlice()'>73</a> | 68 | 2 :heavy_check_mark: | 0 | 7 | 29 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiTests.cs#L37' title='void UiTests.UiAssembly_FeatureSlices_IncludeHomeWithNoCrossSliceDependencies()'>37</a> | 69 | 1 :heavy_check_mark: | 0 | 6 | 17 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiTests.cs#L55' title='void UiTests.UiAssembly_FeatureSlices_IncludePalettesWithNoCrossSliceDependencies()'>55</a> | 70 | 1 :heavy_check_mark: | 0 | 6 | 17 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiTests.cs#L21' title='void UiTests.UiAssembly_ReferencedAssemblies_HasNoProjectReferenceOtherThanDomainAndServiceDefaults()'>21</a> | 76 | 1 :heavy_check_mark: | 0 | 6 | 15 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiTests.cs#L128' title='void UiTests.UiAssembly_Security_DependsOnNoFeatureSlice()'>128</a> | 68 | 1 :heavy_check_mark: | 0 | 8 | 23 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/UiTests.cs#L103' title='void UiTests.UiAssembly_SharedComponents_DependOnNoFeatureSlice()'>103</a> | 67 | 1 :heavy_check_mark: | 0 | 8 | 24 / 7 |

<a href="#UiTests-class-diagram">:link: to `UiTests` class diagram</a>

<a href="#architecture-tests">:top: back to Architecture.Tests</a>

</details>

<details>
<summary>
  <strong id="windowspathtests">
    WindowsPathTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `WindowsPathTests` contains 3 members.
- 39 total lines of source code.
- Approximately 12 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/WindowsPathTests.cs#L22' title='string WindowsPathTests.RepositoryRoot'>22</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/WindowsPathTests.cs#L38' title='string[] WindowsPathTests.TrackedPaths()'>38</a> | 67 | 2 :heavy_check_mark: | 0 | 6 | 16 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Architecture.Tests/WindowsPathTests.cs#L25' title='void WindowsPathTests.TrackedPaths_EveryPath_CanBeCheckedOutOnWindows()'>25</a> | 77 | 1 :heavy_check_mark: | 0 | 3 | 13 / 4 |

<a href="#WindowsPathTests-class-diagram">:link: to `WindowsPathTests` class diagram</a>

<a href="#architecture-tests">:top: back to Architecture.Tests</a>

</details>

</details>

<a href="#architecture-tests">:top: back to Architecture.Tests</a>

<div id='domain-tests-unit'></div>

## Domain.Tests.Unit :heavy_check_mark:

The *Domain.Tests.Unit.csproj* project file contains:

- 2 namespaces.
- 2 named types.
- 316 total lines of source code.
- Approximately 107 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="domain-tests-unit-abstractions">
    Domain.Tests.Unit.Abstractions :heavy_check_mark:
  </strong>
</summary>
<br>

The `Domain.Tests.Unit.Abstractions` namespace contains 1 named types.

- 1 named types.
- 294 total lines of source code.
- Approximately 100 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="resulttests">
    ResultTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ResultTests` contains 20 members.
- 291 total lines of source code.
- Approximately 100 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L18' title='string ResultTests.ErrorMessage'>18</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L55' title='void ResultTests.Fail_Message_ReturnsFailureWithMessageAndNoCode()'>55</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L76' title='void ResultTests.Fail_MessageAndCode_ReturnsFailureWithCode(ResultErrorCode code)'>76</a> | 69 | 1 :heavy_check_mark: | 0 | 5 | 19 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L91' title='void ResultTests.Fail_MessageCodeAndDetails_ReturnsFailureWithDetails()'>91</a> | 75 | 1 :heavy_check_mark: | 0 | 3 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L106' title='void ResultTests.FailOfT_Message_ReturnsFailureWithDefaultValue()'>106</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L122' title='void ResultTests.FailOfT_MessageAndCode_ReturnsFailureWithCode()'>122</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L138' title='void ResultTests.FailOfT_MessageCodeAndDetails_ReturnsFailureWithDetails()'>138</a> | 73 | 1 :heavy_check_mark: | 0 | 3 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L200' title='void ResultTests.FromValue_NonNullValue_ReturnsSuccessWithValue()'>200</a> | 84 | 1 :heavy_check_mark: | 0 | 3 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L254' title='void ResultTests.FromValue_NullValue_ReturnsSameFailureMessageAsTypedFromValue()'>254</a> | 75 | 1 :heavy_check_mark: | 0 | 4 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L272' title='void ResultTests.FromValue_NullValue_ReturnsValidationFailure(string factory)'>272</a> | 68 | 1 :heavy_check_mark: | 0 | 5 | 22 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L226' title='void ResultTests.ImplicitConversion_NonNullValue_ReturnsSuccessWithValue()'>226</a> | 79 | 1 :heavy_check_mark: | 0 | 3 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L240' title='void ResultTests.ImplicitConversion_NullValue_ReturnsFailure()'>240</a> | 79 | 1 :heavy_check_mark: | 0 | 4 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L23' title='void ResultTests.Ok_NoValue_ReturnsSuccessWithoutError()'>23</a> | 83 | 1 :heavy_check_mark: | 0 | 3 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L39' title='void ResultTests.OkOfT_Value_ReturnsSuccessWithValue()'>39</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L292' title='void ResultTests.ResultOfT_PublicSurface_HasNoImplicitConversionToValue()'>292</a> | 75 | 2 :heavy_check_mark: | 0 | 6 | 15 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L20' title='object ResultTests.s_details'>20</a> | 89 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L154' title='void ResultTests.TypedFail_Message_ReturnsFailureWithMessageAndNoCode()'>154</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L170' title='void ResultTests.TypedFail_MessageAndCode_ReturnsFailureWithCode()'>170</a> | 78 | 1 :heavy_check_mark: | 0 | 3 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L185' title='void ResultTests.TypedFail_MessageCodeAndDetails_ReturnsFailureWithDetails()'>185</a> | 75 | 1 :heavy_check_mark: | 0 | 3 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Abstractions/ResultTests.cs#L213' title='void ResultTests.TypedFromValue_NonNullValue_ReturnsSuccessWithValue()'>213</a> | 84 | 1 :heavy_check_mark: | 0 | 3 | 12 / 3 |

<a href="#ResultTests-class-diagram">:link: to `ResultTests` class diagram</a>

<a href="#domain-tests-unit-abstractions">:top: back to Domain.Tests.Unit.Abstractions</a>

</details>

</details>

<details>
<summary>
  <strong id="domain-tests-unit-constants">
    Domain.Tests.Unit.Constants :heavy_check_mark:
  </strong>
</summary>
<br>

The `Domain.Tests.Unit.Constants` namespace contains 1 named types.

- 1 named types.
- 22 total lines of source code.
- Approximately 7 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

<details>
<summary>
  <strong id="applicationconstantstests">
    ApplicationConstantsTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ApplicationConstantsTests` contains 1 members.
- 19 total lines of source code.
- Approximately 7 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Domain.Tests.Unit/Constants/ApplicationConstantsTests.cs#L23' title='void ApplicationConstantsTests.ApplicationConstants_Member_HasExpectedValue(string actual, string expected)'>23</a> | 72 | 1 :heavy_check_mark: | 0 | 3 | 16 / 7 |

<a href="#ApplicationConstantsTests-class-diagram">:link: to `ApplicationConstantsTests` class diagram</a>

<a href="#domain-tests-unit-constants">:top: back to Domain.Tests.Unit.Constants</a>

</details>

</details>

<a href="#domain-tests-unit">:top: back to Domain.Tests.Unit</a>

<div id='scripts-tests-integration'></div>

## Scripts.Tests.Integration :exploding_head:

The *Scripts.Tests.Integration.csproj* project file contains:

- 3 namespaces.
- 21 named types.
- 801 total lines of source code.
- Approximately 323 lines of executable code.
- The highest cyclomatic complexity is 22 :exploding_head:.

<details>
<summary>
  <strong id="global+namespace">
    &lt;global namespace&gt; :heavy_check_mark:
  </strong>
</summary>
<br>

The `<global namespace>` namespace contains 12 named types.

- 12 named types.
- 156 total lines of source code.
- Approximately 71 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="program$">
    &lt;Program&gt;$ :heavy_check_mark:
  </strong>
</summary>
<br>

- The `<Program>$` contains 1 members.
- 127 total lines of source code.
- Approximately 60 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/ScriptParityTests.cs#L1' title='<top-level-statements-entry-point>'>1</a> | 54 | 1 :heavy_check_mark: | 0 | 1 | 127 / 30 |

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="backfillblogpostsparitytests">
    BackfillBlogPostsParityTests :question:
  </strong>
</summary>
<br>

- The `BackfillBlogPostsParityTests` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#BackfillBlogPostsParityTests-class-diagram">:link: to `BackfillBlogPostsParityTests` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="checkcentralpinsparitytests">
    CheckCentralPinsParityTests :question:
  </strong>
</summary>
<br>

- The `CheckCentralPinsParityTests` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#CheckCentralPinsParityTests-class-diagram">:link: to `CheckCentralPinsParityTests` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="detectchangesparitytests">
    DetectChangesParityTests :question:
  </strong>
</summary>
<br>

- The `DetectChangesParityTests` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#DetectChangesParityTests-class-diagram">:link: to `DetectChangesParityTests` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="discovertestsparitytests">
    DiscoverTestsParityTests :question:
  </strong>
</summary>
<br>

- The `DiscoverTestsParityTests` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#DiscoverTestsParityTests-class-diagram">:link: to `DiscoverTestsParityTests` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="draftreleaseparitytests">
    DraftReleaseParityTests :question:
  </strong>
</summary>
<br>

- The `DraftReleaseParityTests` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#DraftReleaseParityTests-class-diagram">:link: to `DraftReleaseParityTests` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="loadtestenvparitytests">
    LoadTestEnvParityTests :question:
  </strong>
</summary>
<br>

- The `LoadTestEnvParityTests` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#LoadTestEnvParityTests-class-diagram">:link: to `LoadTestEnvParityTests` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="paritycasenumbertests">
    ParityCaseNumberTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ParityCaseNumberTests` contains 2 members.
- 17 total lines of source code.
- Approximately 11 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/ScriptParityTests.cs#L120' title='void ParityCaseNumberTests.Cases_EachNumber_IsUsedOnce(string script)'>120</a> | 66 | 1 :heavy_check_mark: | 0 | 6 | 9 / 9 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/ScriptParityTests.cs#L115' title='TheoryData<string> ParityCaseNumberTests.Scripts'>115</a> | 100 | 2 :heavy_check_mark: | 0 | 2 | 2 / 2 |

<a href="#ParityCaseNumberTests-class-diagram">:link: to `ParityCaseNumberTests` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="postclaudereviewparitytests">
    PostClaudeReviewParityTests :question:
  </strong>
</summary>
<br>

- The `PostClaudeReviewParityTests` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#PostClaudeReviewParityTests-class-diagram">:link: to `PostClaudeReviewParityTests` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="releasepostparitytests">
    ReleasePostParityTests :question:
  </strong>
</summary>
<br>

- The `ReleasePostParityTests` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#ReleasePostParityTests-class-diagram">:link: to `ReleasePostParityTests` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="releasequeueparitytests">
    ReleaseQueueParityTests :question:
  </strong>
</summary>
<br>

- The `ReleaseQueueParityTests` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#ReleaseQueueParityTests-class-diagram">:link: to `ReleaseQueueParityTests` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="securityauditparitytests">
    SecurityAuditParityTests :question:
  </strong>
</summary>
<br>

- The `SecurityAuditParityTests` contains 0 members.
- 3 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#SecurityAuditParityTests-class-diagram">:link: to `SecurityAuditParityTests` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

</details>

<details>
<summary>
  <strong id="scripts-tests-integration">
    Scripts.Tests.Integration :heavy_check_mark:
  </strong>
</summary>
<br>

The `Scripts.Tests.Integration` namespace contains 2 named types.

- 2 named types.
- 33 total lines of source code.
- Approximately 5 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

<details>
<summary>
  <strong id="repo">
    Repo :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Repo` contains 4 members.
- 15 total lines of source code.
- Approximately 5 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Repo.cs#L18' title='string Repo.Cases(params string[] parts)'>18</a> | 92 | 1 :heavy_check_mark: | 0 | 3 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Repo.cs#L10' title='string Repo.Path(params string[] parts)'>10</a> | 97 | 1 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Repo.cs#L13' title='string Repo.Project(params string[] parts)'>13</a> | 93 | 1 :heavy_check_mark: | 0 | 3 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Repo.cs#L8' title='string Repo.Root'>8</a> | 84 | 0 :heavy_check_mark: | 0 | 2 | 1 / 2 |

<a href="#Repo-class-diagram">:link: to `Repo` class diagram</a>

<a href="#scripts-tests-integration">:top: back to Scripts.Tests.Integration</a>

</details>

<details>
<summary>
  <strong id="scriptparitytests">
    ScriptParityTests :question:
  </strong>
</summary>
<br>

- The `ScriptParityTests` contains 0 members.
- 3 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#ScriptParityTests-class-diagram">:link: to `ScriptParityTests` class diagram</a>

<a href="#scripts-tests-integration">:top: back to Scripts.Tests.Integration</a>

</details>

</details>

<details>
<summary>
  <strong id="scripts-tests-integration-parity">
    Scripts.Tests.Integration.Parity :exploding_head:
  </strong>
</summary>
<br>

The `Scripts.Tests.Integration.Parity` namespace contains 7 named types.

- 7 named types.
- 612 total lines of source code.
- Approximately 247 lines of executable code.
- The highest cyclomatic complexity is 22 :exploding_head:.

<details>
<summary>
  <strong id="paritycase">
    ParityCase :exploding_head:
  </strong>
</summary>
<br>

- The `ParityCase` contains 17 members.
- 146 total lines of source code.
- Approximately 54 lines of executable code.
- The highest cyclomatic complexity is 22 :exploding_head:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L37' title='ParityCase.ParityCase(string script, string name)'>37</a> | 78 | 1 :heavy_check_mark: | 0 | 1 | 6 / 3 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L60' title='IReadOnlyList<string> ParityCase.Args'>60</a> | 97 | 2 :heavy_check_mark: | 0 | 2 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L91' title='Regex ParityCase.Assignment()'>91</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L93' title='void ParityCase.Check()'>93</a> | 46 | 22 :exploding_head: | 0 | 10 | 58 / 26 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L35' title='string ParityCase.Dir'>35</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L69' title='IEnumerable<KeyValuePair<string, string>> ParityCase.Environment()'>69</a> | 68 | 4 :heavy_check_mark: | 0 | 8 | 14 / 6 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L62' title='int ParityCase.ExpectedCode'>62</a> | 97 | 2 :heavy_check_mark: | 0 | 1 | 1 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L64' title='IReadOnlyList<string> ParityCase.ExpectedStderr'>64</a> | 97 | 2 :heavy_check_mark: | 0 | 2 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L46' title='bool ParityCase.Has(string file)'>46</a> | 92 | 2 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L53' title='ParityCase ParityCase.Load(string script, string name)'>53</a> | 80 | 1 :heavy_check_mark: | 0 | 0 | 7 / 3 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L34' title='string ParityCase.Name'>34</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L49' title='IEnumerable<string> ParityCase.Names(string script)'>49</a> | 97 | 1 :heavy_check_mark: | 0 | 3 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L44' title='string ParityCase.Path(string file)'>44</a> | 97 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L84' title='List<string> ParityCase.ReadLines(string file)'>84</a> | 89 | 3 :heavy_check_mark: | 0 | 3 | 3 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L33' title='string ParityCase.Script'>33</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L66' title='byte[] ParityCase.Stdin'>66</a> | 94 | 4 :heavy_check_mark: | 0 | 1 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityCase.cs#L88' title='Regex ParityCase.VariableName()'>88</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |

<a href="#ParityCase-class-diagram">:link: to `ParityCase` class diagram</a>

<a href="#scripts-tests-integration-parity">:top: back to Scripts.Tests.Integration.Parity</a>

</details>

<details>
<summary>
  <strong id="parityrun">
    ParityRun :exploding_head:
  </strong>
</summary>
<br>

- The `ParityRun` contains 13 members.
- 204 total lines of source code.
- Approximately 87 lines of executable code.
- The highest cyclomatic complexity is 15 :exploding_head:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityRun.cs#L194' title='Task<string> ParityRun.DiffAsync(string expected, byte[] actual, string tmp, CancellationToken cancellation)'>194</a> | 74 | 1 :heavy_check_mark: | 0 | 4 | 7 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityRun.cs#L28' title='string[] ParityRun.DroppedNames'>28</a> | 83 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityRun.cs#L26' title='string[] ParityRun.DroppedPrefixes'>26</a> | 85 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityRun.cs#L33' title='Dictionary<string, string> ParityRun.GitEnvironment(string runRoot)'>33</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 10 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityRun.cs#L43' title='Dictionary<string, string> ParityRun.GitIdentity'>43</a> | 81 | 0 :heavy_check_mark: | 0 | 2 | 8 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityRun.cs#L54' title='Dictionary<string, string> ParityRun.Isolated()'>54</a> | 72 | 4 :heavy_check_mark: | 0 | 4 | 11 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityRun.cs#L202' title='Task ParityRun.Must(Task<Ran> running, string what)'>202</a> | 82 | 4 :heavy_check_mark: | 0 | 6 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityRun.cs#L78' title='Task<List<string>> ParityRun.ProblemsAsync(ParityCase @case, CancellationToken cancellation)'>78</a> | 72 | 1 :heavy_check_mark: | 0 | 6 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityRun.cs#L92' title='Task<List<string>> ParityRun.RunAsync(ParityCase @case, string entry, string tmp, CancellationToken cancellation)'>92</a> | 37 | 15 :exploding_head: | 0 | 19 | 76 / 50 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityRun.cs#L66' title='string ParityRun.SearchPath(string bin)'>66</a> | 76 | 2 :heavy_check_mark: | 0 | 6 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityRun.cs#L170' title='Task ParityRun.SetupAsync(ParityCase @case, string script, string folder, string scratch, string bin, Dictionary<string, string> git, CancellationToken cancellation)'>170</a> | 69 | 2 :heavy_check_mark: | 0 | 10 | 11 / 5 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityRun.cs#L24' title='TimeSpan ParityRun.Timeout'>24</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ParityRun.cs#L183' title='Task<List<string>> ParityRun.TreeProblemsAsync(string? expected, string cwd, string tmp, CancellationToken cancellation)'>183</a> | 63 | 4 :heavy_check_mark: | 0 | 7 | 12 / 9 |

<a href="#ParityRun-class-diagram">:link: to `ParityRun` class diagram</a>

<a href="#scripts-tests-integration-parity">:top: back to Scripts.Tests.Integration.Parity</a>

</details>

<details>
<summary>
  <strong id="ran">
    Ran :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Ran` contains 7 members.
- 9 total lines of source code.
- Approximately 6 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/Tool.cs#L6' title='Ran.Ran(int? Code, byte[] Stdout, byte[] Stderr)'>6</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 9 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/Tool.cs#L6' title='int? Ran.Code'>6</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/Tool.cs#L6' title='byte[] Ran.Stderr'>6</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/Tool.cs#L12' title='string Ran.StderrText'>12</a> | 100 | 2 :heavy_check_mark: | 0 | 1 | 1 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/Tool.cs#L6' title='byte[] Ran.Stdout'>6</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/Tool.cs#L10' title='string Ran.StdoutText'>10</a> | 100 | 2 :heavy_check_mark: | 0 | 1 | 1 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/Tool.cs#L8' title='bool Ran.TimedOut'>8</a> | 96 | 2 :heavy_check_mark: | 0 | 1 | 1 / 2 |

<a href="#Ran-class-diagram">:link: to `Ran` class diagram</a>

<a href="#scripts-tests-integration-parity">:top: back to Scripts.Tests.Integration.Parity</a>

</details>

<details>
<summary>
  <strong id="scriptbuilds">
    ScriptBuilds :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ScriptBuilds` contains 6 members.
- 48 total lines of source code.
- Approximately 22 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ScriptBuilds.cs#L19' title='Task<string> ScriptBuilds.BuildAsync(string script)'>19</a> | 67 | 5 :heavy_check_mark: | 0 | 8 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ScriptBuilds.cs#L33' title='Dictionary<string, string> ScriptBuilds.BuildEnvironment()'>33</a> | 66 | 1 :heavy_check_mark: | 0 | 3 | 12 / 8 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ScriptBuilds.cs#L10' title='ConcurrentDictionary<string, Lazy<Task<string>>> ScriptBuilds.Builds'>10</a> | 93 | 0 :heavy_check_mark: | 0 | 4 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ScriptBuilds.cs#L13' title='string ScriptBuilds.Dotnet'>13</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ScriptBuilds.cs#L16' title='Task<string> ScriptBuilds.EntryAsync(string script)'>16</a> | 84 | 1 :heavy_check_mark: | 0 | 4 | 3 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/ScriptBuilds.cs#L45' title='string ScriptBuilds.FindDotnet()'>45</a> | 78 | 4 :heavy_check_mark: | 0 | 5 | 7 / 3 |

<a href="#ScriptBuilds-class-diagram">:link: to `ScriptBuilds` class diagram</a>

<a href="#scripts-tests-integration-parity">:top: back to Scripts.Tests.Integration.Parity</a>

</details>

<details>
<summary>
  <strong id="stderrpatterns">
    StderrPatterns :warning:
  </strong>
</summary>
<br>

- The `StderrPatterns` contains 4 members.
- 64 total lines of source code.
- Approximately 30 lines of executable code.
- The highest cyclomatic complexity is 9 :warning:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/StderrPatterns.cs#L11' title='string StderrPatterns.AnyLines'>11</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/StderrPatterns.cs#L37' title='bool StderrPatterns.Fits(List<Regex?> patterns, List<string> lines)'>37</a> | 55 | 9 :warning: | 0 | 4 | 32 / 16 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/StderrPatterns.cs#L14' title='List<string> StderrPatterns.Lines(string text)'>14</a> | 78 | 2 :heavy_check_mark: | 0 | 3 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/StderrPatterns.cs#L23' title='List<string> StderrPatterns.Problems(IReadOnlyList<string> patterns, string stderr)'>23</a> | 62 | 5 :heavy_check_mark: | 0 | 7 | 13 / 10 |

<a href="#StderrPatterns-class-diagram">:link: to `StderrPatterns` class diagram</a>

<a href="#scripts-tests-integration-parity">:top: back to Scripts.Tests.Integration.Parity</a>

</details>

<details>
<summary>
  <strong id="stderrpatternstests">
    StderrPatternsTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `StderrPatternsTests` contains 7 members.
- 38 total lines of source code.
- Approximately 14 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/StderrPatternsTests.cs#L12' title='void StderrPatternsTests.Lines_Text_SplitsItAsMapfileDoes(string text, int count)'>12</a> | 71 | 1 :heavy_check_mark: | 0 | 5 | 8 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/StderrPatternsTests.cs#L16' title='void StderrPatternsTests.Problems_EachLineMatchesItsPattern_ReturnsNone()'>16</a> | 95 | 1 :heavy_check_mark: | 0 | 3 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/StderrPatternsTests.cs#L34' title='void StderrPatternsTests.Problems_EllipsisBeforeALastPattern_BacktracksToFindIt()'>34</a> | 93 | 1 :heavy_check_mark: | 0 | 4 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/StderrPatternsTests.cs#L30' title='void StderrPatternsTests.Problems_EllipsisLine_MatchesAnyNumberOfLines(string stderr)'>30</a> | 81 | 1 :heavy_check_mark: | 0 | 5 | 5 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/StderrPatternsTests.cs#L38' title='void StderrPatternsTests.Problems_EllipsisWithAMissingLastPattern_ReportsTheMismatch()'>38</a> | 93 | 1 :heavy_check_mark: | 0 | 4 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/StderrPatternsTests.cs#L20' title='void StderrPatternsTests.Problems_ExtraLine_ReportsTheLineCount()'>20</a> | 95 | 1 :heavy_check_mark: | 0 | 3 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/StderrPatternsTests.cs#L24' title='void StderrPatternsTests.Problems_LineThatDoesNotMatch_NamesTheLineAndItsPattern()'>24</a> | 95 | 1 :heavy_check_mark: | 0 | 3 | 3 / 1 |

<a href="#StderrPatternsTests-class-diagram">:link: to `StderrPatternsTests` class diagram</a>

<a href="#scripts-tests-integration-parity">:top: back to Scripts.Tests.Integration.Parity</a>

</details>

<details>
<summary>
  <strong id="tool">
    Tool :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Tool` contains 4 members.
- 85 total lines of source code.
- Approximately 34 lines of executable code.
- The highest cyclomatic complexity is 7 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/Tool.cs#L29' title='Dictionary<string, string> Tool.CleanEnvironment()'>29</a> | 70 | 4 :heavy_check_mark: | 0 | 4 | 12 / 6 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/Tool.cs#L21' title='string[] Tool.InheritedPrefixes'>21</a> | 83 | 0 :heavy_check_mark: | 0 | 1 | 5 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/Tool.cs#L41' title='Task<Ran> Tool.RunAsync(string file, IEnumerable<string> args, string cwd, IReadOnlyDictionary<string, string>? environment = null, byte[]? stdin = null, TimeSpan? timeout = null, CancellationToken cancellation = null)'>41</a> | 49 | 7 :heavy_check_mark: | 0 | 14 | 51 / 25 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Integration/Parity/Tool.cs#L94' title='string? Tool.Which(string command)'>94</a> | 86 | 2 :heavy_check_mark: | 0 | 2 | 6 / 2 |

<a href="#Tool-class-diagram">:link: to `Tool` class diagram</a>

<a href="#scripts-tests-integration-parity">:top: back to Scripts.Tests.Integration.Parity</a>

</details>

</details>

<a href="#scripts-tests-integration">:top: back to Scripts.Tests.Integration</a>

<div id='scripts-tests-unit'></div>

## Scripts.Tests.Unit :exploding_head:

The *Scripts.Tests.Unit.csproj* project file contains:

- 6 namespaces.
- 104 named types.
- 25,236 total lines of source code.
- Approximately 10,917 lines of executable code.
- The highest cyclomatic complexity is 487 :exploding_head:.

<details>
<summary>
  <strong id="global+namespace">
    &lt;global namespace&gt; :exploding_head:
  </strong>
</summary>
<br>

The `<global namespace>` namespace contains 41 named types.

- 41 named types.
- 13,982 total lines of source code.
- Approximately 6,442 lines of executable code.
- The highest cyclomatic complexity is 487 :exploding_head:.

<details>
<summary>
  <strong id="">
     :question:
  </strong>
</summary>
<br>

- The `` contains 0 members.
- 9 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#-class-diagram">:link: to `` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="program$">
    &lt;Program&gt;$ :exploding_head:
  </strong>
</summary>
<br>

- The `<Program>$` contains 12 members.
- 10,792 total lines of source code.
- Approximately 5,082 lines of executable code.
- The highest cyclomatic complexity is 487 :exploding_head:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L1' title='<top-level-statements-entry-point>'>1</a> | 26 | 9 :warning: | 0 | 12 | 477 / 166 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L1' title='<top-level-statements-entry-point>'>1</a> | 49 | 1 :heavy_check_mark: | 0 | 4 | 271 / 33 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L1' title='<top-level-statements-entry-point>'>1</a> | 20 | 11 :radioactive: | 0 | 24 | 835 / 234 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.cs#L1' title='<top-level-statements-entry-point>'>1</a> | 35 | 3 :heavy_check_mark: | 0 | 6 | 132 / 106 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L1' title='<top-level-statements-entry-point>'>1</a> | 24 | 2 :heavy_check_mark: | 0 | 18 | 601 / 208 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditTests.cs#L1' title='<top-level-statements-entry-point>'>1</a> | 32 | 2 :heavy_check_mark: | 0 | 5 | 1,410 / 132 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L3' title='<top-level-statements-entry-point>'>3</a> | 0 | 156 :exploding_head: | 0 | 39 | 878 / 337 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L4' title='<top-level-statements-entry-point>'>4</a> | 77 | 2 :heavy_check_mark: | 0 | 3 | 556 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L53' title='<top-level-statements-entry-point>'>53</a> | 20 | 61 :exploding_head: | 0 | 29 | 1,567 / 142 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L11' title='<top-level-statements-entry-point>'>11</a> | 0 | 487 :exploding_head: | 0 | 41 | 2,979 / 1,118 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L3' title='<top-level-statements-entry-point>'>3</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 291 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L14' title='<top-level-statements-entry-point>'>14</a> | 35 | 24 :exploding_head: | 0 | 25 | 795 / 61 |

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="arguments">
    Arguments :question:
  </strong>
</summary>
<br>

- The `Arguments` contains 0 members.
- 7 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#Arguments-class-diagram">:link: to `Arguments` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="backfillblogposts">
    BackfillBlogPosts :warning:
  </strong>
</summary>
<br>

- The `BackfillBlogPosts` contains 10 members.
- 137 total lines of source code.
- Approximately 76 lines of executable code.
- The highest cyclomatic complexity is 8 :warning:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L132' title='int BackfillBlogPosts.Command(IEnumerable<string> args, TextWriter stdout, TextWriter stderr, Action<Inputs>? run = null, Func<string, string?>? getenv = null)'>132</a> | 54 | 6 :heavy_check_mark: | 0 | 14 | 32 / 15 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L84' title='bool BackfillBlogPosts.HasPost(string blogDir, BigInteger prNumber)'>84</a> | 94 | 1 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L36' title='bool BackfillBlogPosts.IsDigit(string text)'>36</a> | 73 | 5 :heavy_check_mark: | 0 | 1 | 12 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L62' title='List<JsonNode?> BackfillBlogPosts.ListedReleasesOf(IReleaseGitHub gh, ISet<BigInteger>? waitFor, TextWriter log, int attempts = null, int delay = null, Action<int>? sleep = null)'>62</a> | 54 | 5 :heavy_check_mark: | 0 | 13 | 22 / 18 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L49' title='HashSet<BigInteger>? BackfillBlogPosts.ParsePrNumbers(string? text)'>49</a> | 67 | 6 :heavy_check_mark: | 0 | 8 | 12 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L108' title='List<BigInteger> BackfillBlogPosts.Run(string repository, IReleaseGitHub gh, string root = ".", bool regenerate = false, ISet<BigInteger>? only = null, string? apiKey = null, string model = null, UrlOpen? urlopen = null, ISet<BigInteger>? waitFor = null, Action<int>? sleep = null, TextWriter? log = null)'>108</a> | 51 | 3 :heavy_check_mark: | 0 | 16 | 19 / 18 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L87' title='List<(BigInteger Pr, string Tag)> BackfillBlogPosts.SelectReleases(IEnumerable<JsonNode?> releases, string blogDir, TextWriter log, bool regenerate = false, ISet<BigInteger>? only = null)'>87</a> | 59 | 8 :warning: | 0 | 16 | 20 / 11 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L32' title='string BackfillBlogPosts.Usage'>32</a> | 89 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L28' title='int BackfillBlogPosts.WaitAttempts'>28</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L29' title='int BackfillBlogPosts.WaitDelay'>29</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#BackfillBlogPosts-class-diagram">:link: to `BackfillBlogPosts` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="blogpost">
    BlogPost :heavy_check_mark:
  </strong>
</summary>
<br>

- The `BlogPost` contains 7 members.
- 2 total lines of source code.
- Approximately 4 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L84' title='BlogPost.BlogPost(string File, string Pr, string Title, string Date, string Tag, string Excerpt = "")'>84</a> | 87 | 1 :heavy_check_mark: | 0 | 0 | 2 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L84' title='string BlogPost.Date'>84</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L84' title='string BlogPost.Excerpt'>84</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L84' title='string BlogPost.File'>84</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L84' title='string BlogPost.Pr'>84</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L84' title='string BlogPost.Tag'>84</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L84' title='string BlogPost.Title'>84</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |

<a href="#BlogPost-class-diagram">:link: to `BlogPost` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="budget">
    Budget :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Budget` contains 4 members.
- 26 total lines of source code.
- Approximately 4 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L159' title='Budget.Budget(Caps caps)'>159</a> | 80 | 1 :heavy_check_mark: | 0 | 3 | 12 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L157' title='Dictionary<string, long> Budget.Left'>157</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L172' title='void Budget.Spend(string kind, long amount)'>172</a> | 82 | 2 :heavy_check_mark: | 0 | 4 | 6 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L156' title='Dictionary<string, long> Budget.totals'>156</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |

<a href="#Budget-class-diagram">:link: to `Budget` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="calledprocesserror">
    CalledProcessError :question:
  </strong>
</summary>
<br>

- The `CalledProcessError` contains 0 members.
- 4 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#CalledProcessError-class-diagram">:link: to `CalledProcessError` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="centralpins">
    CentralPins :question:
  </strong>
</summary>
<br>

- The `CentralPins` contains 0 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#CentralPins-class-diagram">:link: to `CentralPins` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="codeblock">
    CodeBlock :heavy_check_mark:
  </strong>
</summary>
<br>

- The `CodeBlock` contains 7 members.
- 12 total lines of source code.
- Approximately 1 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L97' title='int CodeBlock.Indent'>97</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L96' title='string CodeBlock.Info'>96</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L99' title='bool CodeBlock.Joins'>99</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L93' title='string CodeBlock.Kind'>93</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L94' title='required CodeBlock.List<>(int , Lines )'>94</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L95' title='required CodeBlock.List<>(string , Content )'>95</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L98' title='bool CodeBlock.Nested'>98</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |

<a href="#CodeBlock-class-diagram">:link: to `CodeBlock` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="container">
    Container :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Container` contains 3 members.
- 6 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L841' title='bool Container.HasContent'>841</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L839' title='bool Container.Quote'>839</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L840' title='int Container.Width'>840</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |

<a href="#Container-class-diagram">:link: to `Container` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="exhausted">
    Exhausted :question:
  </strong>
</summary>
<br>

- The `Exhausted` contains 0 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#Exhausted-class-diagram">:link: to `Exhausted` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="findings">
    Findings :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Findings` contains 6 members.
- 3 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L185' title='Findings.Findings(bool Transitive, List<(string Path, string Name)> Unreferenced, List<string> Unreadable, List<Problem> Problems, List<(string Where, string Value)> UnreadSettings)'>185</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 3 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L185' title='List<Problem> Findings.Problems'>185</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L185' title='bool Findings.Transitive'>185</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L185' title='List<string> Findings.Unreadable'>185</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L185' title='List<(string Where, string Value)> Findings.UnreadSettings'>185</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L185' title='List<(string Path, string Name)> Findings.Unreferenced'>185</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 0 |

<a href="#Findings-class-diagram">:link: to `Findings` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="ghissues">
    GhIssues :question:
  </strong>
</summary>
<br>

- The `GhIssues` contains 0 members.
- 3 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#GhIssues-class-diagram">:link: to `GhIssues` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="github">
    GitHub :question:
  </strong>
</summary>
<br>

- The `GitHub` contains 0 members.
- 3 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#GitHub-class-diagram">:link: to `GitHub` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="html">
    Html :radioactive:
  </strong>
</summary>
<br>

- The `Html` contains 5 members.
- 48 total lines of source code.
- Approximately 19 lines of executable code.
- The highest cyclomatic complexity is 11 :radioactive:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L2938' title='Regex Html.CharRef'>2,938</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L2935' title='string Html.Escape(string text)'>2,935</a> | 89 | 1 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L2942' title='Dictionary<int, string> Html.InvalidCharRefs'>2,942</a> | 78 | 0 :heavy_check_mark: | 0 | 3 | 3 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L2947' title='bool Html.InvalidCodePoint(int value)'>2,947</a> | 87 | 2 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L2951' title='string Html.Unescape(string text)'>2,951</a> | 55 | 11 :radioactive: | 0 | 6 | 29 / 14 |

<a href="#Html-class-diagram">:link: to `Html` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="releasepost-htmlend">
    ReleasePost.HtmlEnd :question:
  </strong>
</summary>
<br>

- The `ReleasePost.HtmlEnd` contains 0 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#ReleasePost.HtmlEnd-class-diagram">:link: to `ReleasePost.HtmlEnd` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="inlineitem">
    InlineItem :question:
  </strong>
</summary>
<br>

- The `InlineItem` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#InlineItem-class-diagram">:link: to `InlineItem` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="inlinekind">
    InlineKind :heavy_check_mark:
  </strong>
</summary>
<br>

- The `InlineKind` contains 5 members.
- 10 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L108' title='InlineKind.AngleDestination'>108</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L109' title='InlineKind.BareDestination'>109</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L107' title='InlineKind.Comment'>107</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L110' title='InlineKind.DefinitionText'>110</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L106' title='InlineKind.Span'>106</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |

<a href="#InlineKind-class-diagram">:link: to `InlineKind` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="backfillblogposts-inputs">
    BackfillBlogPosts.Inputs :heavy_check_mark:
  </strong>
</summary>
<br>

- The `BackfillBlogPosts.Inputs` contains 7 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L128' title='Inputs.Inputs(string Repository, bool Regenerate, ISet<BigInteger>? Only, string? ApiKey, string Model, ISet<BigInteger>? WaitFor)'>128</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 2 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L128' title='string? Inputs.ApiKey'>128</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L128' title='string Inputs.Model'>128</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L128' title='ISet<BigInteger>? Inputs.Only'>128</a> | 100 | 0 :heavy_check_mark: | 0 | 3 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L128' title='bool Inputs.Regenerate'>128</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L128' title='string Inputs.Repository'>128</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/BackfillBlogPosts.cs#L128' title='ISet<BigInteger>? Inputs.WaitFor'>128</a> | 100 | 0 :heavy_check_mark: | 0 | 3 | 1 / 0 |

<a href="#BackfillBlogPosts.Inputs-class-diagram">:link: to `BackfillBlogPosts.Inputs` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="malformedfindings">
    MalformedFindings :question:
  </strong>
</summary>
<br>

- The `MalformedFindings` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#MalformedFindings-class-diagram">:link: to `MalformedFindings` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="markdownheading">
    MarkdownHeading :question:
  </strong>
</summary>
<br>

- The `MarkdownHeading` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#MarkdownHeading-class-diagram">:link: to `MarkdownHeading` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="paragraphtext">
    ParagraphText :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ParagraphText` contains 6 members.
- 49 total lines of source code.
- Approximately 24 lines of executable code.
- The highest cyclomatic complexity is 7 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L1480' title='ParagraphText.ParagraphText(string text, int start, int end, IReadOnlyList<int> prefixes, int line)'>1,480</a> | 56 | 7 :heavy_check_mark: | 0 | 4 | 23 / 15 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L1477' title='Dictionary<string, int> ParagraphText.closes'>1,477</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L1505' title='int? ParagraphText.Html(int start)'>1,505</a> | 64 | 3 :heavy_check_mark: | 0 | 6 | 12 / 7 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L1478' title='string ParagraphText.kept'>1,478</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L1476' title='List<int> ParagraphText.keptStarts'>1,476</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L1475' title='List<int> ParagraphText.textStarts'>1,475</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |

<a href="#ParagraphText-class-diagram">:link: to `ParagraphText` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="postclaudereview">
    PostClaudeReview :exploding_head:
  </strong>
</summary>
<br>

- The `PostClaudeReview` contains 55 members.
- 682 total lines of source code.
- Approximately 294 lines of executable code.
- The highest cyclomatic complexity is 28 :exploding_head:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L735' title='string PostClaudeReview.Badge(string? severity)'>735</a> | 76 | 3 :heavy_check_mark: | 0 | 6 | 8 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L453' title='Dictionary<string, string> PostClaudeReview.BadgeColours'>453</a> | 84 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L465' title='string PostClaudeReview.BlankFillers'>465</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L743' title='Regex PostClaudeReview.BoldTitle'>743</a> | 86 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L916' title='(Review Review, Func<IReadOnlyList<string?>, string> Linked) PostClaudeReview.BuildReview(Report report, List<Finding> findings, Dictionary<string, HashSet<BigInteger>> commentable, string head, Func<string, int?>? lineCount = null, string? effort = null, IReadOnlyList<string>? notes = null)'>916</a> | 62 | 1 :heavy_check_mark: | 0 | 14 | 12 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L792' title='string PostClaudeReview.Bullets(IEnumerable<string> items)'>792</a> | 84 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L783' title='List<T> PostClaudeReview.BySeverity<T>(IEnumerable<T> items, Func<T, string?> severity)'>783</a> | 82 | 3 :heavy_check_mark: | 0 | 5 | 3 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L789' title='string PostClaudeReview.Cell(string text)'>789</a> | 92 | 1 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L447' title='string PostClaudeReview.ChangesRecommended'>447</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L705' title='IEnumerable<(string Text, UnicodeCategory Category)> PostClaudeReview.CodePoints(string text)'>705</a> | 74 | 3 :heavy_check_mark: | 0 | 4 | 14 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L410' title='Regex PostClaudeReview.Credential'>410</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L404' title='string PostClaudeReview.CredentialPattern'>404</a> | 84 | 0 :heavy_check_mark: | 0 | 1 | 5 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L423' title='Regex PostClaudeReview.CredentialStart'>423</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L422' title='string PostClaudeReview.CredentialStartPattern'>422</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L686' title='string PostClaudeReview.DefuseSuggestions(string body)'>686</a> | 94 | 1 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L572' title='Dictionary<string, HashSet<BigInteger>> PostClaudeReview.DiffLines(IEnumerable<JsonElement> files)'>572</a> | 53 | 15 :exploding_head: | 0 | 11 | 41 / 18 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L786' title='string PostClaudeReview.EscapeLinkText(string text)'>786</a> | 95 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L461' title='string PostClaudeReview.ExtrasCut'>461</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L626' title='BigInteger? PostClaudeReview.HunkStart(string row)'>626</a> | 50 | 17 :exploding_head: | 0 | 8 | 40 / 21 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L566' title='bool PostClaudeReview.IsStrings(JsonElement value)'>566</a> | 85 | 2 :heavy_check_mark: | 0 | 2 | 1 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L395' title='string PostClaudeReview.Marker'>395</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L458' title='int PostClaudeReview.MaxBody'>458</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L459' title='int PostClaudeReview.MaxEffort'>459</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L425' title='int PostClaudeReview.MaxPath'>425</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L454' title='int PostClaudeReview.MaxTitle'>454</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L419' title='int PostClaudeReview.MaxTokenRun'>419</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L448' title='string PostClaudeReview.NoChangesRecommended'>448</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L449' title='string PostClaudeReview.OffDiffHeader'>449</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L397' title='string PostClaudeReview.OffDiffMarker'>397</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L441' title='Regex PostClaudeReview.OneLineSuggestion'>441</a> | 83 | 0 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L510' title='(Report Report, List<Finding> Findings) PostClaudeReview.ParseFindings(string text)'>510</a> | 44 | 28 :exploding_head: | 0 | 14 | 58 / 25 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L807' title='(List<(Finding Finding, Comment Comment)> Threads, List<string> OffDiff) PostClaudeReview.PlaceFindings(IEnumerable<Finding> findings, Dictionary<string, HashSet<BigInteger>> commentable, Func<string, int?>? lineCount = null)'>807</a> | 53 | 8 :warning: | 0 | 13 | 31 / 18 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L980' title='string PostClaudeReview.Prog'>980</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L966' title='string PostClaudeReview.Quote(string path)'>966</a> | 70 | 3 :heavy_check_mark: | 0 | 4 | 15 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L667' title='(Report Report, List<Finding> Findings, int Count) PostClaudeReview.Redact(Report report, List<Finding> findings)'>667</a> | 58 | 5 :heavy_check_mark: | 0 | 10 | 19 / 15 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L468' title='(string Text, int Count) PostClaudeReview.RedactCredentials(string text)'>468</a> | 59 | 3 :heavy_check_mark: | 0 | 3 | 22 / 13 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L411' title='string PostClaudeReview.Redacted'>411</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L494' title='(string Text, int Count) PostClaudeReview.RedactPath(string path)'>494</a> | 69 | 2 :heavy_check_mark: | 0 | 3 | 16 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L839' title='string PostClaudeReview.RenderBody(Report report, List<Finding> findings, List<(Finding Finding, Comment Comment)> threads, List<string> offDiff, string? effort = null, IReadOnlyList<string>? notes = null, IReadOnlyList<string?>? links = null)'>839</a> | 37 | 26 :exploding_head: | 0 | 10 | 75 / 48 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L774' title='string PostClaudeReview.RStrip(string text)'>774</a> | 77 | 3 :heavy_check_mark: | 0 | 3 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L984' title='int PostClaudeReview.Run(IReadOnlyList<string> args, Func<string, string?> env, TextWriter stdout, TextWriter stderr, Func<string, GitHub>? github = null)'>984</a> | 39 | 19 :exploding_head: | 0 | 23 | 90 / 43 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L445' title='string[] PostClaudeReview.Severities'>445</a> | 89 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L428' title='string PostClaudeReview.Space'>428</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L756' title='List<string> PostClaudeReview.Split(string text)'>756</a> | 62 | 7 :heavy_check_mark: | 0 | 4 | 18 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L568' title='List<string> PostClaudeReview.Strings(JsonElement value)'>568</a> | 91 | 1 :heavy_check_mark: | 0 | 3 | 1 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L436' title='Regex PostClaudeReview.SuggestionFence'>436</a> | 86 | 0 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L692' title='bool PostClaudeReview.SuggestionLineIsSafe(string fence, string line)'>692</a> | 63 | 6 :heavy_check_mark: | 0 | 4 | 15 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L929' title='List<string?> PostClaudeReview.ThreadLinks(IReadOnlyList<Comment> comments, IReadOnlyList<JsonElement> posted)'>929</a> | 53 | 16 :exploding_head: | 0 | 13 | 37 / 15 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L747' title='string PostClaudeReview.TitleOf(string body)'>747</a> | 71 | 3 :heavy_check_mark: | 0 | 3 | 9 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L421' title='Regex PostClaudeReview.TokenChain'>421</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L420' title='string PostClaudeReview.TokenChainPattern'>420</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L612' title='bool PostClaudeReview.Truthy(JsonElement value)'>612</a> | 89 | 1 :heavy_check_mark: | 0 | 2 | 11 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L722' title='string PostClaudeReview.VetSuggestions(string body)'>722</a> | 69 | 6 :heavy_check_mark: | 0 | 2 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L795' title='string PostClaudeReview.WhatChanged(Report report)'>795</a> | 68 | 5 :heavy_check_mark: | 0 | 3 | 10 / 6 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L460' title='string PostClaudeReview.WhatChangedCut'>460</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#PostClaudeReview-class-diagram">:link: to `PostClaudeReview` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="problem">
    Problem :question:
  </strong>
</summary>
<br>

- The `Problem` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#Problem-class-diagram">:link: to `Problem` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="py">
    Py :exploding_head:
  </strong>
</summary>
<br>

- The `Py` contains 20 members.
- 292 total lines of source code.
- Approximately 126 lines of executable code.
- The highest cyclomatic complexity is 17 :exploding_head:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L388' title='int Py.CompareCodePoints(string a, string b)'>388</a> | 67 | 7 :heavy_check_mark: | 0 | 3 | 13 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1452' title='int Py.CompareCodePoints(string a, string b)'>1,452</a> | 67 | 7 :heavy_check_mark: | 0 | 3 | 13 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L379' title='string Py.Head(string text, int count)'>379</a> | 74 | 5 :heavy_check_mark: | 0 | 3 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1443' title='string Py.Head(string text, int count)'>1,443</a> | 74 | 5 :heavy_check_mark: | 0 | 3 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L440' title='BigInteger? Py.Int(string text)'>440</a> | 49 | 17 :exploding_head: | 0 | 7 | 35 / 22 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1504' title='BigInteger? Py.Int(string text)'>1,504</a> | 49 | 17 :exploding_head: | 0 | 7 | 35 / 22 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L361' title='bool Py.IsSpace(char c)'>361</a> | 92 | 2 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1425' title='bool Py.IsSpace(char c)'>1,425</a> | 92 | 2 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L364' title='int Py.Len(string text)'>364</a> | 69 | 3 :heavy_check_mark: | 0 | 1 | 14 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1428' title='int Py.Len(string text)'>1,428</a> | 69 | 3 :heavy_check_mark: | 0 | 1 | 14 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L434' title='string Py.Lower(string text)'>434</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1498' title='string Py.Lower(string text)'>1,498</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L402' title='Comparer<string> Py.Order'>402</a> | 87 | 0 :heavy_check_mark: | 0 | 2 | 1 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1466' title='Comparer<string> Py.Order'>1,466</a> | 87 | 0 :heavy_check_mark: | 0 | 2 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L475' title='string Py.Repr(string text)'>475</a> | 58 | 14 :x: | 0 | 4 | 29 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1539' title='string Py.Repr(string text)'>1,539</a> | 58 | 14 :x: | 0 | 4 | 29 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L415' title='List<string> Py.SplitLines(string text)'>415</a> | 61 | 7 :heavy_check_mark: | 0 | 4 | 18 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1479' title='List<string> Py.SplitLines(string text)'>1,479</a> | 61 | 7 :heavy_check_mark: | 0 | 4 | 18 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L404' title='string Py.Strip(string text)'>404</a> | 72 | 5 :heavy_check_mark: | 0 | 3 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1468' title='string Py.Strip(string text)'>1,468</a> | 72 | 5 :heavy_check_mark: | 0 | 3 | 9 / 4 |

<a href="#Py-class-diagram">:link: to `Py` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="pyerror">
    PyError :question:
  </strong>
</summary>
<br>

- The `PyError` contains 0 members.
- 5 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#PyError-class-diagram">:link: to `PyError` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="pyjson">
    PyJson :exploding_head:
  </strong>
</summary>
<br>

- The `PyJson` contains 14 members.
- 179 total lines of source code.
- Approximately 55 lines of executable code.
- The highest cyclomatic complexity is 16 :exploding_head:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L226' title='JsonElement PyJson.AsJson(string text)'>226</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 5 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L263' title='string PyJson.FloatRepr(double number)'>263</a> | 49 | 16 :exploding_head: | 0 | 3 | 31 / 20 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L189' title='BigInteger? PyJson.Integer(JsonElement value)'>189</a> | 77 | 3 :heavy_check_mark: | 0 | 4 | 11 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L185' title='bool PyJson.IsIntegerText(string raw)'>185</a> | 94 | 1 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L200' title='IEnumerable<JsonElement> PyJson.Iterate(JsonElement value)'>200</a> | 81 | 5 :heavy_check_mark: | 0 | 5 | 15 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L215' title='IEnumerable<string> PyJson.Keys(JsonElement value)'>215</a> | 78 | 3 :heavy_check_mark: | 0 | 5 | 10 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L120' title='JsonDocumentOptions PyJson.Options'>120</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L122' title='JsonElement PyJson.Parse(string text)'>122</a> | 69 | 3 :heavy_check_mark: | 0 | 6 | 18 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L143' title='void PyJson.RefuseLongIntegers(JsonElement value)'>143</a> | 86 | 8 :warning: | 0 | 5 | 21 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L246' title='string PyJson.Repr(JsonElement value)'>246</a> | 74 | 2 :heavy_check_mark: | 0 | 5 | 14 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L244' title='string PyJson.Str(JsonElement value)'>244</a> | 93 | 2 :heavy_check_mark: | 0 | 2 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L181' title='string? PyJson.String(JsonElement value, string key)'>181</a> | 89 | 3 :heavy_check_mark: | 0 | 3 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L164' title='bool PyJson.TryGet(JsonElement value, string key, out JsonElement found)'>164</a> | 67 | 4 :heavy_check_mark: | 0 | 3 | 17 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L232' title='string PyJson.TypeName(JsonElement value)'>232</a> | 88 | 2 :heavy_check_mark: | 0 | 4 | 9 / 1 |

<a href="#PyJson-class-diagram">:link: to `PyJson` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="pypath">
    PyPath :warning:
  </strong>
</summary>
<br>

- The `PyPath` contains 2 members.
- 54 total lines of source code.
- Approximately 24 lines of executable code.
- The highest cyclomatic complexity is 9 :warning:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L546' title='Comparer<string> PyPath.Order'>546</a> | 69 | 2 :heavy_check_mark: | 0 | 4 | 9 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L507' title='string PyPath.Resolve(string path)'>507</a> | 53 | 9 :warning: | 0 | 8 | 38 / 19 |

<a href="#PyPath-class-diagram">:link: to `PyPath` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="ran">
    Ran :question:
  </strong>
</summary>
<br>

- The `Ran` contains 0 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#Ran-class-diagram">:link: to `Ran` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="refused">
    Refused :question:
  </strong>
</summary>
<br>

- The `Refused` contains 0 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#Refused-class-diagram">:link: to `Refused` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="releaseentry">
    ReleaseEntry :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ReleaseEntry` contains 7 members.
- 11 total lines of source code.
- Approximately 2 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L75' title='string ReleaseEntry.Date'>75</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L78' title='string? ReleaseEntry.Name'>78</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L80' title='string ReleaseEntry.PostUrl'>80</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L76' title='string ReleaseEntry.Pr'>76</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L74' title='string ReleaseEntry.Tag'>74</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L77' title='string ReleaseEntry.Title'>77</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L79' title='string ReleaseEntry.Url'>79</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#ReleaseEntry-class-diagram">:link: to `ReleaseEntry` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="releasepost">
    ReleasePost :x:
  </strong>
</summary>
<br>

- The `ReleasePost` contains 76 members.
- 547 total lines of source code.
- Approximately 201 lines of executable code.
- The highest cyclomatic complexity is 12 :x:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L118' title='string ReleasePost.AnthropicUrl'>118</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L119' title='int ReleasePost.ApiTimeoutSeconds'>119</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L370' title='string ReleasePost.AreaOf(string path)'>370</a> | 85 | 2 :heavy_check_mark: | 0 | 1 | 1 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L126' title='string[] ReleasePost.Areas'>126</a> | 87 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L141' title='string ReleasePost.AS'>141</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L148' title='Regex ReleasePost.At(string pattern, RegexOptions options = null)'>148</a> | 83 | 1 :heavy_check_mark: | 0 | 3 | 2 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L649' title='Regex ReleasePost.AtxHeading'>649</a> | 90 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L659' title='HtmlEnd ReleasePost.Blank'>659</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L412' title='string ReleasePost.BuildDiff(IEnumerable<JsonNode?> files, int limit = null)'>412</a> | 60 | 5 :heavy_check_mark: | 0 | 6 | 18 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L432' title='string ReleasePost.BuildPrompt(JsonNode? pr, IEnumerable<JsonNode?> commits, string diff)'>432</a> | 73 | 5 :heavy_check_mark: | 0 | 4 | 13 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L366' title='string ReleasePost.CodeName(string name)'>366</a> | 89 | 2 :heavy_check_mark: | 0 | 4 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L218' title='IEnumerable<int> ReleasePost.CodePoints(string text)'>218</a> | 72 | 4 :heavy_check_mark: | 0 | 2 | 14 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L316' title='string ReleasePost.CommitSubject(JsonNode? commit)'>316</a> | 75 | 3 :heavy_check_mark: | 0 | 4 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L194' title='string ReleasePost.Cut(string text, int start, int end)'>194</a> | 83 | 2 :heavy_check_mark: | 0 | 3 | 5 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L117' title='string ReleasePost.DefaultModel'>117</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L328' title='Regex ReleasePost.DefinitionLikeSubject'>328</a> | 90 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L130' title='HashSet<string> ReleasePost.DiffExcludedNames'>130</a> | 91 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L131' title='HashSet<string> ReleasePost.DiffExcludedPaths'>131</a> | 91 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L132' title='string[] ReleasePost.DiffExcludedPrefixes'>132</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L120' title='int ReleasePost.DiffLimit'>120</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L529' title='Regex ReleasePost.EmailPattern(string pinSource)'>529</a> | 69 | 3 :heavy_check_mark: | 0 | 4 | 13 / 6 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L517' title='string ReleasePost.EmailPinFile'>517</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L244' title='bool ReleasePost.Exists(string path)'>244</a> | 72 | 4 :heavy_check_mark: | 0 | 4 | 15 / 5 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L651' title='Regex ReleasePost.Fence'>651</a> | 90 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L372' title='string ReleasePost.FileName(JsonNode? file)'>372</a> | 91 | 2 :heavy_check_mark: | 0 | 5 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L192' title='string ReleasePost.From(string text, int start)'>192</a> | 92 | 2 :heavy_check_mark: | 0 | 3 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L270' title='JsonNode? ReleasePost.Get(JsonNode? node, string key)'>270</a> | 90 | 3 :heavy_check_mark: | 0 | 5 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L654' title='Regex ReleasePost.IndentedCode'>654</a> | 90 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L213' title='bool ReleasePost.IsAlnum(int codePoint)'>213</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L207' title='bool ReleasePost.IsAlnumAt(string text, int pos, out int width)'>207</a> | 78 | 5 :heavy_check_mark: | 0 | 1 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L404' title='bool ReleasePost.IsExcludedFromDiff(string path)'>404</a> | 76 | 4 :heavy_check_mark: | 0 | 4 | 6 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L525' title='bool ReleasePost.IsLocalPart(char c)'>525</a> | 90 | 2 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L267' title='string ReleasePost.Join(string folder, string name)'>267</a> | 82 | 3 :heavy_check_mark: | 0 | 1 | 1 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L314' title='Regex ReleasePost.LineEnding'>314</a> | 90 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L185' title='void ReleasePost.Log(TextWriter log, string message)'>185</a> | 86 | 1 :heavy_check_mark: | 0 | 2 | 5 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L152' title='Match? ReleasePost.Match(Regex regex, string text, int pos = 0)'>152</a> | 73 | 3 :heavy_check_mark: | 0 | 4 | 7 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L161' title='Match? ReleasePost.Match(Regex regex, string text, int pos, int end)'>161</a> | 74 | 3 :heavy_check_mark: | 0 | 4 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L171' title='string ReleasePost.NoCase(string pattern)'>171</a> | 88 | 2 :heavy_check_mark: | 0 | 1 | 3 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L124' title='HashSet<string> ReleasePost.NoSummaryAuthors'>124</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L445' title='byte[] ReleasePost.Open(SummaryRequest request, int timeout)'>445</a> | 64 | 3 :heavy_check_mark: | 0 | 9 | 16 / 9 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L127' title='string ReleasePost.OtherArea'>127</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L233' title='BigInteger ReleasePost.ParseInt(string digits)'>233</a> | 100 | 2 :heavy_check_mark: | 0 | 5 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L260' title='string ReleasePost.PathText(string path)'>260</a> | 72 | 4 :heavy_check_mark: | 0 | 1 | 7 / 4 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L660' title='Regex? ReleasePost.Pattern'>660</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L522' title='Regex ReleasePost.PinEmailDefinition'>522</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L363' title='Regex ReleasePost.PlainName'>363</a> | 90 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L201' title='string ReleasePost.PyLower(string text)'>201</a> | 95 | 1 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L139' title='string ReleasePost.PyNS'>139</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L138' title='string ReleasePost.PyS'>138</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L204' title='List<string> ReleasePost.PySplit(string text)'>204</a> | 84 | 1 :heavy_check_mark: | 0 | 4 | 2 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L143' title='string ReleasePost.PyW'>143</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L145' title='Regex ReleasePost.R(string pattern, RegexOptions options = null)'>145</a> | 85 | 1 :heavy_check_mark: | 0 | 3 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L239' title='string ReleasePost.ReadText(string path)'>239</a> | 97 | 1 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L543' title='string ReleasePost.RedactEmails(string text, Regex pattern, out int count)'>543</a> | 62 | 4 :heavy_check_mark: | 0 | 4 | 18 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L566' title='string? ReleasePost.RedactSummary(string? summary, string root, TextWriter log, string? repoUrl = null)'>566</a> | 59 | 5 :heavy_check_mark: | 0 | 6 | 31 / 12 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L519' title='string ReleasePost.RemovedEmail'>519</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L330' title='string ReleasePost.RenderCommits(IEnumerable<JsonNode?> commits)'>330</a> | 53 | 8 :warning: | 0 | 11 | 32 / 16 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L375' title='string ReleasePost.RenderFiles(IReadOnlyList<JsonNode?> files)'>375</a> | 54 | 11 :radioactive: | 0 | 8 | 28 / 16 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L462' title='string? ReleasePost.RequestSummary(string apiKey, string model, string prompt, UrlOpen? urlopen = null, TextWriter? log = null)'>462</a> | 49 | 12 :x: | 0 | 15 | 50 / 22 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L614' title='IEnumerable<string> ReleasePost.SectionReadings(string post)'>614</a> | 67 | 2 :heavy_check_mark: | 0 | 5 | 10 / 7 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L652' title='Regex ReleasePost.SetextUnderline'>652</a> | 90 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L285' title='string ReleasePost.Slugify(string title)'>285</a> | 77 | 2 :heavy_check_mark: | 0 | 1 | 6 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L276' title='string ReleasePost.Str(JsonNode? node)'>276</a> | 89 | 1 :heavy_check_mark: | 0 | 4 | 9 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L630' title='string ReleasePost.SummaryAsWritten(string summary, string? root = null, string? repoUrl = null)'>630</a> | 77 | 1 :heavy_check_mark: | 0 | 2 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L604' title='IEnumerable<string> ReleasePost.SummaryReadings(string post)'>604</a> | 79 | 3 :heavy_check_mark: | 0 | 3 | 21 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L634' title='string ReleasePost.SummarySection(string summary)'>634</a> | 93 | 1 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L121' title='int ReleasePost.TableSize'>121</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L273' title='string? ReleasePost.Text(JsonNode? node)'>273</a> | 91 | 3 :heavy_check_mark: | 0 | 4 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L653' title='Regex ReleasePost.ThematicBreak'>653</a> | 90 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L176' title='string ReleasePost.Unicode(string pattern)'>176</a> | 82 | 1 :heavy_check_mark: | 0 | 1 | 10 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L236' title='string ReleasePost.Universal(string text)'>236</a> | 92 | 1 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L135' title='UTF8Encoding ReleasePost.Utf8'>135</a> | 91 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L294' title='(BigInteger, BigInteger, BigInteger) ReleasePost.VersionKey(string? tag)'>294</a> | 60 | 7 :heavy_check_mark: | 0 | 4 | 19 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L150' title='Regex ReleasePost.Whole(string pattern, RegexOptions options = null)'>150</a> | 83 | 1 :heavy_check_mark: | 0 | 3 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L639' title='string ReleasePost.WriteBody(IEnumerable<string> sections, string? root, string? repoUrl)'>639</a> | 78 | 2 :heavy_check_mark: | 0 | 4 | 10 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L241' title='void ReleasePost.WriteText(string path, string text)'>241</a> | 94 | 1 :heavy_check_mark: | 0 | 2 | 1 / 1 |

<a href="#ReleasePost-class-diagram">:link: to `ReleasePost` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="releasequeue">
    ReleaseQueue :exploding_head:
  </strong>
</summary>
<br>

- The `ReleaseQueue` contains 19 members.
- 211 total lines of source code.
- Approximately 104 lines of executable code.
- The highest cyclomatic complexity is 19 :exploding_head:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L150' title='string? ReleaseQueue.AuthorOf(JsonNode? pr)'>150</a> | 88 | 2 :heavy_check_mark: | 0 | 3 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L118' title='(string? Tag, BigInteger? Pr) ReleaseQueue.CutoffRelease(IEnumerable<JsonNode?> releases)'>118</a> | 67 | 7 :heavy_check_mark: | 0 | 9 | 15 / 6 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L86' title='string ReleaseQueue.Dependabot'>86</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L97' title='bool ReleaseQueue.IsReleaseTag(string tag)'>97</a> | 63 | 7 :heavy_check_mark: | 0 | 1 | 18 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L245' title='bool ReleaseQueue.IsSha(string text)'>245</a> | 82 | 2 :heavy_check_mark: | 0 | 1 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L196' title='string ReleaseQueue.ListText(IEnumerable<BigInteger> numbers)'>196</a> | 88 | 1 :heavy_check_mark: | 0 | 3 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L136' title='Dictionary<string, int> ReleaseQueue.MainHistoryOrder()'>136</a> | 68 | 2 :heavy_check_mark: | 0 | 6 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L115' title='BigInteger ReleaseQueue.Number(JsonNode? pr)'>115</a> | 94 | 1 :heavy_check_mark: | 0 | 5 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L242' title='string ReleaseQueue.OneLine(string text)'>242</a> | 86 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L153' title='bool ReleaseQueue.Owed(JsonNode? pr, ISet<BigInteger> released, Func<string, bool> inCutoff)'>153</a> | 83 | 7 :heavy_check_mark: | 0 | 7 | 6 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L83' title='int ReleaseQueue.PageSize'>83</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L165' title='List<BigInteger> ReleaseQueue.Queue(IEnumerable<JsonNode?> pulls, ISet<BigInteger> released, Func<string, bool> inCutoff, bool hasCutoff, BigInteger? trigger = null, JsonNode? triggerPull = null, IReadOnlyDictionary<string, int>? mainOrder = null)'>165</a> | 49 | 11 :radioactive: | 0 | 16 | 34 / 24 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L249' title='int ReleaseQueue.Run(IEnumerable<string> args, TextWriter stdout, TextWriter stderr, Func<string, IQueueGitHub>? gh = null, Func<string, string, bool>? contains = null, IReadOnlyDictionary<string, int>? mainOrder = null, Action<TimeSpan>? wait = null)'>249</a> | 44 | 19 :exploding_head: | 0 | 22 | 44 / 28 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L92' title='int ReleaseQueue.ShaReads'>92</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L93' title='TimeSpan ReleaseQueue.ShaWait'>93</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L85' title='string ReleaseQueue.SkipMarker'>85</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L147' title='bool ReleaseQueue.TagContains(string tag, string sha)'>147</a> | 92 | 1 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L201' title='BigInteger? ReleaseQueue.TriggerOf(IQueueGitHub github, string sha, TextWriter stderr, Action<TimeSpan> wait)'>201</a> | 52 | 8 :warning: | 0 | 12 | 42 / 20 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L88' title='string ReleaseQueue.Usage'>88</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#ReleaseQueue-class-diagram">:link: to `ReleaseQueue` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="repo">
    Repo :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Repo` contains 3 members.
- 10 total lines of source code.
- Approximately 4 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Repo.cs#L8' title='string Repo.Path(params string[] parts)'>8</a> | 97 | 1 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Repo.cs#L6' title='string Repo.Root'>6</a> | 84 | 0 :heavy_check_mark: | 0 | 2 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Repo.cs#L11' title='string Repo.Workflow(string name)'>11</a> | 93 | 1 :heavy_check_mark: | 0 | 1 | 2 / 1 |

<a href="#Repo-class-diagram">:link: to `Repo` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="script">
    Script :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Script` contains 12 members.
- 178 total lines of source code.
- Approximately 58 lines of executable code.
- The highest cyclomatic complexity is 7 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L282' title='Ran Script.Capture(IReadOnlyList<string> argv, string? cwd = null)'>282</a> | 61 | 3 :heavy_check_mark: | 0 | 7 | 22 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1346' title='Ran Script.Capture(IReadOnlyList<string> argv, string? cwd = null)'>1,346</a> | 61 | 3 :heavy_check_mark: | 0 | 7 | 22 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L304' title='byte[] Script.CheckOutput(IReadOnlyList<string> argv, string? cwd = null)'>304</a> | 74 | 2 :heavy_check_mark: | 0 | 6 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1368' title='byte[] Script.CheckOutput(IReadOnlyList<string> argv, string? cwd = null)'>1,368</a> | 74 | 2 :heavy_check_mark: | 0 | 6 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L226' title='int Script.Run(Func<TextWriter, TextWriter, int> main)'>226</a> | 93 | 1 :heavy_check_mark: | 0 | 5 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L231' title='int Script.Run(Func<TextWriter, TextWriter, int> main, TextWriter stdout, TextWriter stderr)'>231</a> | 75 | 1 :heavy_check_mark: | 0 | 4 | 17 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1290' title='int Script.Run(Func<TextWriter, TextWriter, int> main)'>1,290</a> | 93 | 1 :heavy_check_mark: | 0 | 5 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1295' title='int Script.Run(Func<TextWriter, TextWriter, int> main, TextWriter stdout, TextWriter stderr)'>1,295</a> | 75 | 1 :heavy_check_mark: | 0 | 4 | 17 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L267' title='string Script.Which(string name, string? path)'>267</a> | 70 | 7 :heavy_check_mark: | 0 | 5 | 16 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1331' title='string Script.Which(string name, string? path)'>1,331</a> | 70 | 7 :heavy_check_mark: | 0 | 5 | 16 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L251' title='void Script.Write(TextWriter writer, string text)'>251</a> | 79 | 2 :heavy_check_mark: | 0 | 3 | 14 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1315' title='void Script.Write(TextWriter writer, string text)'>1,315</a> | 79 | 2 :heavy_check_mark: | 0 | 3 | 14 / 4 |

<a href="#Script-class-diagram">:link: to `Script` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="securityaudit">
    SecurityAudit :exploding_head:
  </strong>
</summary>
<br>

- The `SecurityAudit` contains 41 members.
- 596 total lines of source code.
- Approximately 324 lines of executable code.
- The highest cyclomatic complexity is 23 :exploding_head:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L471' title='AuditSection SecurityAudit.Actions(IAuditGitHub gh, JsonNode? want)'>471</a> | 45 | 16 :exploding_head: | 0 | 6 | 53 / 28 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L269' title='AuditSection SecurityAudit.Alerts(IAuditGitHub gh, string title, string kind, string dismissedStates, string[] reasons, string permission, string? site, JsonNode? allowed)'>269</a> | 45 | 14 :x: | 0 | 9 | 47 / 28 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L167' title='string[] SecurityAudit.AlertsThresholds'>167</a> | 87 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L164' title='string[] SecurityAudit.AllowedActions'>164</a> | 89 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L238' title='List<AuditSection> SecurityAudit.Audit(IAuditGitHub gh, JsonNode baseline, string repository)'>238</a> | 69 | 2 :heavy_check_mark: | 0 | 6 | 26 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L330' title='AuditSection SecurityAudit.Branch(IAuditGitHub gh, JsonNode baseline, string branch)'>330</a> | 42 | 17 :exploding_head: | 0 | 8 | 58 / 37 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L198' title='string SecurityAudit.Code(string? value)'>198</a> | 67 | 8 :warning: | 0 | 6 | 14 / 6 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L261' title='string[] SecurityAudit.CodeScanningReasons'>261</a> | 89 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L213' title='string SecurityAudit.Count(int count, string one, string many)'>213</a> | 91 | 2 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L151' title='string SecurityAudit.Creator'>151</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L260' title='string[] SecurityAudit.DependabotReasons'>260</a> | 86 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L527' title='AuditSection SecurityAudit.Environments(IAuditGitHub gh, ApiResponse environments, JsonNode? want)'>527</a> | 43 | 18 :exploding_head: | 0 | 10 | 52 / 37 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L184' title='JsonNode? SecurityAudit.Field(JsonNode? node, params string[] keys)'>184</a> | 78 | 4 :heavy_check_mark: | 0 | 5 | 6 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L178' title='bool? SecurityAudit.Flag(JsonNode? node, string key)'>178</a> | 88 | 5 :heavy_check_mark: | 0 | 6 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L161' title='string[] SecurityAudit.ForkPolicies'>161</a> | 89 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L148' title='string SecurityAudit.IssueTitle'>148</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L191' title='List<JsonNode?> SecurityAudit.Items(JsonNode? node)'>191</a> | 96 | 2 :heavy_check_mark: | 0 | 7 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L182' title='string SecurityAudit.Json(bool? flag)'>182</a> | 91 | 1 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L580' title='AuditSection SecurityAudit.KeysAndHooks(IAuditGitHub gh, JsonNode baseline, string? site)'>580</a> | 46 | 13 :x: | 0 | 8 | 42 / 26 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L149' title='string SecurityAudit.Label'>149</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L699' title='void SecurityAudit.Lines(StringBuilder text, List<string> lines)'>699</a> | 81 | 3 :heavy_check_mark: | 0 | 4 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L224' title='string SecurityAudit.Link(string? site, string page)'>224</a> | 92 | 2 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L153' title='int SecurityAudit.MaxBody'>153</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L155' title='int SecurityAudit.MaxLines'>155</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L156' title='int SecurityAudit.MaxValue'>156</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L227' title='List<AuditSection> SecurityAudit.NoToken()'>227</a> | 98 | 1 :heavy_check_mark: | 0 | 3 | 5 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L175' title='long? SecurityAudit.Number(JsonNode? node, string key)'>175</a> | 88 | 5 :heavy_check_mark: | 0 | 6 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L217' title='Regex SecurityAudit.OwnerAndName'>217</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L669' title='string SecurityAudit.Report(string repository, IReadOnlyList<AuditSection> sections)'>669</a> | 54 | 7 :heavy_check_mark: | 0 | 6 | 31 / 18 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L732' title='JsonObject SecurityAudit.Results(string repository, IReadOnlyList<AuditSection> sections)'>732</a> | 75 | 1 :heavy_check_mark: | 0 | 7 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L389' title='void SecurityAudit.RulesOnBranch(List<JsonNode?> rules, JsonNode? want, string branch, List<string> state, List<string> findings)'>389</a> | 37 | 23 :exploding_head: | 0 | 7 | 66 / 52 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L621' title='AuditSection SecurityAudit.SecretNames(IAuditGitHub gh, JsonNode? want, ApiResponse environments)'>621</a> | 47 | 10 :radioactive: | 0 | 12 | 45 / 28 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L311' title='AuditSection SecurityAudit.SecretScanning(IAuditGitHub gh, JsonNode baseline)'>311</a> | 59 | 7 :heavy_check_mark: | 0 | 10 | 18 / 11 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L168' title='string[] SecurityAudit.SecurityAlertsThresholds'>168</a> | 86 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L221' title='string? SecurityAudit.Site(string repository)'>221</a> | 93 | 2 :heavy_check_mark: | 0 | 3 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L193' title='List<string> SecurityAudit.Strings(JsonNode? node)'>193</a> | 83 | 3 :heavy_check_mark: | 0 | 8 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L172' title='string? SecurityAudit.Text(JsonNode? node, string key)'>172</a> | 88 | 5 :heavy_check_mark: | 0 | 6 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L457' title='void SecurityAudit.Threshold(List<JsonNode?> tools, string? name, string key, string[] ranks, string? wanted, string branch, List<string> findings)'>457</a> | 60 | 6 :heavy_check_mark: | 0 | 4 | 14 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L708' title='string SecurityAudit.Track(IIssueGitHub gh, string repository, IReadOnlyList<AuditSection> sections, string runUrl)'>708</a> | 56 | 5 :heavy_check_mark: | 0 | 4 | 24 / 15 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L210' title='string SecurityAudit.Unread(string what, ApiResponse response, string permission)'>210</a> | 94 | 1 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L158' title='string SecurityAudit.Usage'>158</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#SecurityAudit-class-diagram">:link: to `SecurityAudit` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="summaryrequest">
    SummaryRequest :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SummaryRequest` contains 4 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L66' title='SummaryRequest.SummaryRequest(string Url, IReadOnlyDictionary<string, string> Headers, byte[] Data)'>66</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 2 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L66' title='byte[] SummaryRequest.Data'>66</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L66' title='IReadOnlyDictionary<string, string> SummaryRequest.Headers'>66</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L66' title='string SummaryRequest.Url'>66</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |

<a href="#SummaryRequest-class-diagram">:link: to `SummaryRequest` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="surrogateescape">
    SurrogateEscape :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SurrogateEscape` contains 4 members.
- 86 total lines of source code.
- Approximately 40 lines of executable code.
- The highest cyclomatic complexity is 7 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L318' title='string SurrogateEscape.Decode(ReadOnlySpan<byte> bytes)'>318</a> | 65 | 3 :heavy_check_mark: | 0 | 6 | 18 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1382' title='string SurrogateEscape.Decode(ReadOnlySpan<byte> bytes)'>1,382</a> | 65 | 3 :heavy_check_mark: | 0 | 6 | 18 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/Gh.cs#L337' title='byte[] SurrogateEscape.Encode(string text)'>337</a> | 60 | 7 :heavy_check_mark: | 0 | 6 | 18 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L1401' title='byte[] SurrogateEscape.Encode(string text)'>1,401</a> | 60 | 7 :heavy_check_mark: | 0 | 6 | 18 / 11 |

<a href="#SurrogateEscape-class-diagram">:link: to `SurrogateEscape` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="unknownmergeorder">
    UnknownMergeOrder :question:
  </strong>
</summary>
<br>

- The `UnknownMergeOrder` contains 0 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#UnknownMergeOrder-class-diagram">:link: to `UnknownMergeOrder` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="urlopen">
    UrlOpen :question:
  </strong>
</summary>
<br>

- The `UrlOpen` contains 0 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#UrlOpen-class-diagram">:link: to `UrlOpen` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

<details>
<summary>
  <strong id="values">
    Values :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Values` contains 3 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L598' title='Values.Values(Dictionary<string, HashSet<string>> Found, Dictionary<string, int> Widest)'>598</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 2 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L598' title='Dictionary<string, HashSet<string>> Values.Found'>598</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L598' title='Dictionary<string, int> Values.Widest'>598</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |

<a href="#Values-class-diagram">:link: to `Values` class diagram</a>

<a href="#global+namespace">:top: back to &lt;global namespace&gt;</a>

</details>

</details>

<details>
<summary>
  <strong id="baseline">
    Baseline :radioactive:
  </strong>
</summary>
<br>

The `Baseline` namespace contains 26 named types.

- 26 named types.
- 1,243 total lines of source code.
- Approximately 240 lines of executable code.
- The highest cyclomatic complexity is 11 :radioactive:.

<details>
<summary>
  <strong id="">
     :question:
  </strong>
</summary>
<br>

- The `` contains 0 members.
- 7 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#-class-diagram">:link: to `` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="apiresponse">
    ApiResponse :question:
  </strong>
</summary>
<br>

- The `ApiResponse` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#ApiResponse-class-diagram">:link: to `ApiResponse` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="arguments">
    Arguments :question:
  </strong>
</summary>
<br>

- The `Arguments` contains 0 members.
- 5 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#Arguments-class-diagram">:link: to `Arguments` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="auditsection">
    AuditSection :heavy_check_mark:
  </strong>
</summary>
<br>

- The `AuditSection` contains 4 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L46' title='AuditSection.AuditSection(string Title, List<string> State, List<string> Findings)'>46</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 2 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L46' title='List<string> AuditSection.Findings'>46</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L46' title='List<string> AuditSection.State'>46</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L46' title='string AuditSection.Title'>46</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |

<a href="#AuditSection-class-diagram">:link: to `AuditSection` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="caps">
    Caps :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Caps` contains 14 members.
- 21 total lines of source code.
- Approximately 14 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L16' title='int Caps.MaxBytes'>16</a> | 100 | 2 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L21' title='int Caps.MaxDepth'>21</a> | 100 | 2 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L24' title='int Caps.MaxExpansions'>24</a> | 100 | 2 :heavy_check_mark: | 0 | 0 | 2 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L30' title='long Caps.MaxFiles'>30</a> | 100 | 2 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L19' title='int Caps.MaxGlobalJsonBytes'>19</a> | 100 | 2 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L20' title='int Caps.MaxGlobalJsonFiles'>20</a> | 100 | 2 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L28' title='int Caps.MaxId'>28</a> | 100 | 2 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L29' title='long Caps.MaxIds'>29</a> | 100 | 2 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L22' title='long Caps.MaxNodes'>22</a> | 100 | 2 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L32' title='int Caps.MaxPrinted'>32</a> | 100 | 2 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L31' title='int Caps.MaxShown'>31</a> | 100 | 2 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L17' title='long Caps.MaxTotalBytes'>17</a> | 100 | 2 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L25' title='long Caps.MaxTotalExpansions'>25</a> | 100 | 2 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L27' title='int Caps.MaxValue'>27</a> | 100 | 2 :heavy_check_mark: | 0 | 0 | 2 / 1 |

<a href="#Caps-class-diagram">:link: to `Caps` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="detectchanges">
    DetectChanges :warning:
  </strong>
</summary>
<br>

- The `DetectChanges` contains 8 members.
- 65 total lines of source code.
- Approximately 26 lines of executable code.
- The highest cyclomatic complexity is 9 :warning:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DetectChanges.cs#L14' title='List<string> DetectChanges.ChangedPaths(string @base, string head = "HEAD", string? cwd = null)'>14</a> | 68 | 1 :heavy_check_mark: | 0 | 5 | 7 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DetectChanges.cs#L21' title='string? DetectChanges.FirstCodePath(IEnumerable<string> paths)'>21</a> | 90 | 1 :heavy_check_mark: | 0 | 3 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DetectChanges.cs#L25' title='string DetectChanges.ForLog(string path)'>25</a> | 92 | 1 :heavy_check_mark: | 0 | 1 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DetectChanges.cs#L31' title='bool DetectChanges.IsActionsBump(IReadOnlyCollection<string> paths, string author, string headRef)'>31</a> | 80 | 5 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DetectChanges.cs#L28' title='bool DetectChanges.IsCodeChange(IReadOnlyCollection<string> paths)'>28</a> | 91 | 2 :heavy_check_mark: | 0 | 3 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DetectChanges.cs#L10' title='bool DetectChanges.IsDoc(string path)'>10</a> | 93 | 2 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DetectChanges.cs#L38' title='int DetectChanges.Run(IEnumerable<string> args, TextWriter stdout, TextWriter stderr, string? cwd = null)'>38</a> | 55 | 9 :warning: | 0 | 7 | 31 / 13 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DetectChanges.cs#L7' title='string DetectChanges.Usage'>7</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#DetectChanges-class-diagram">:link: to `DetectChanges` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="discovertests">
    DiscoverTests :radioactive:
  </strong>
</summary>
<br>

- The `DiscoverTests` contains 22 members.
- 270 total lines of source code.
- Approximately 102 lines of executable code.
- The highest cyclomatic complexity is 11 :radioactive:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L71' title='bool DiscoverTests.Applies(XElement element, string name, string property, string path, TextWriter log)'>71</a> | 65 | 7 :heavy_check_mark: | 0 | 4 | 17 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L25' title='bool? DiscoverTests.ConditionHolds(string condition, string name)'>25</a> | 65 | 3 :heavy_check_mark: | 0 | 3 | 20 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L176' title='IEnumerable<string> DiscoverTests.Csprojs(string folder)'>176</a> | 68 | 7 :heavy_check_mark: | 0 | 6 | 27 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L99' title='bool? DiscoverTests.Declared(string path, string name, string property, TextWriter log)'>99</a> | 61 | 8 :warning: | 0 | 4 | 21 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L96' title='bool? DiscoverTests.DeclaredIsTestProject(string path, string name, TextWriter log)'>96</a> | 92 | 1 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L203' title='(List<string> Projects, List<MatrixEntry> Entries) DiscoverTests.Discover(string root, TextWriter log)'>203</a> | 69 | 2 :heavy_check_mark: | 0 | 10 | 8 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L161' title='MatrixEntry DiscoverTests.Entry(string csproj, string root, TextWriter log)'>161</a> | 66 | 4 :heavy_check_mark: | 0 | 5 | 13 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L60' title='bool DiscoverTests.HasUnresolvedOperand(string condition)'>60</a> | 73 | 3 :heavy_check_mark: | 0 | 2 | 10 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L20' title='Regex DiscoverTests.ImportsParentProps'>20</a> | 91 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L138' title='bool DiscoverTests.IsTestProject(string csproj, string root, TextWriter log)'>138</a> | 92 | 1 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L46' title='string DiscoverTests.LocalName(XElement element)'>46</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L212' title='string DiscoverTests.Matrix(IEnumerable<MatrixEntry> entries)'>212</a> | 61 | 3 :heavy_check_mark: | 0 | 4 | 29 / 10 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L22' title='Regex DiscoverTests.NameComparison'>22</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L21' title='Regex DiscoverTests.NameMethod'>21</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L121' title='string? DiscoverTests.NearestProps(string folder, string root)'>121</a> | 71 | 5 :heavy_check_mark: | 0 | 2 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L87' title='string DiscoverTests.ReadText(string path, bool sig = false)'>87</a> | 72 | 3 :heavy_check_mark: | 0 | 4 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L142' title='bool DiscoverTests.Resolves(string csproj, string root, string property, TextWriter log)'>142</a> | 62 | 7 :heavy_check_mark: | 0 | 4 | 19 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L242' title='int DiscoverTests.Run(IEnumerable<string> args, TextWriter stdout, TextWriter stderr)'>242</a> | 52 | 11 :radioactive: | 0 | 8 | 41 / 18 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L135' title='string DiscoverTests.Stem(string name)'>135</a> | 92 | 2 :heavy_check_mark: | 0 | 3 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L50' title='string DiscoverTests.Text(XElement element)'>50</a> | 84 | 1 :heavy_check_mark: | 0 | 2 | 4 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L16' title='string DiscoverTests.Usage'>16</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L55' title='string DiscoverTests.UsesTestEnvProperty'>55</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#DiscoverTests-class-diagram">:link: to `DiscoverTests` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="draftrelease">
    DraftRelease :heavy_check_mark:
  </strong>
</summary>
<br>

- The `DraftRelease` contains 6 members.
- 70 total lines of source code.
- Approximately 28 lines of executable code.
- The highest cyclomatic complexity is 7 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DraftRelease.cs#L18' title='string DraftRelease.Marker'>18</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DraftRelease.cs#L22' title='List<BigInteger> DraftRelease.NamedPrs(string? body)'>22</a> | 62 | 7 :heavy_check_mark: | 0 | 9 | 18 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DraftRelease.cs#L40' title='string DraftRelease.PublishBody(string? body, BigInteger prNumber, string notes)'>40</a> | 65 | 4 :heavy_check_mark: | 0 | 7 | 14 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DraftRelease.cs#L58' title='int DraftRelease.Run(IEnumerable<string> args, Func<string> stdin, TextWriter stdout, TextWriter stderr)'>58</a> | 62 | 2 :heavy_check_mark: | 0 | 7 | 25 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DraftRelease.cs#L55' title='string DraftRelease.Str(BigInteger number)'>55</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DraftRelease.cs#L16' title='string DraftRelease.Usage'>16</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#DraftRelease-class-diagram">:link: to `DraftRelease` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="entry">
    Entry :question:
  </strong>
</summary>
<br>

- The `Entry` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#Entry-class-diagram">:link: to `Entry` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="files">
    Files :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Files` contains 8 members.
- 79 total lines of source code.
- Approximately 25 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L49' title='List<Entry> Files.List(string folder)'>49</a> | 74 | 3 :heavy_check_mark: | 0 | 9 | 12 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L62' title='Stat Files.LStat(string path)'>62</a> | 67 | 4 :heavy_check_mark: | 0 | 6 | 18 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L83' title='SafeFileHandle Files.Open(string path)'>83</a> | 70 | 5 :heavy_check_mark: | 0 | 4 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L122' title='int Files.OpenFile(string path, int flags)'>122</a> | 85 | 1 :heavy_check_mark: | 0 | 3 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L99' title='byte[] Files.Read(SafeFileHandle handle, int count)'>99</a> | 73 | 3 :heavy_check_mark: | 0 | 4 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L109' title='List<string> Files.SortedValues(IEnumerable<string> values)'>109</a> | 100 | 1 :heavy_check_mark: | 0 | 5 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L112' title='string Files.StrError(Exception error)'>112</a> | 90 | 1 :heavy_check_mark: | 0 | 4 | 9 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/CheckCentralPins.cs#L96' title='FileHandleType Files.TypeOf(SafeFileHandle handle)'>96</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 2 / 1 |

<a href="#Files-class-diagram">:link: to `Files` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="ghaudit">
    GhAudit :question:
  </strong>
</summary>
<br>

- The `GhAudit` contains 0 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#GhAudit-class-diagram">:link: to `GhAudit` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="htmlentities">
    HtmlEntities :heavy_check_mark:
  </strong>
</summary>
<br>

- The `HtmlEntities` contains 2 members.
- 214 total lines of source code.
- Approximately 6 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/HtmlEntities.cs#L9' title='FrozenDictionary<string, string> HtmlEntities.Html5'>9</a> | 69 | 0 :heavy_check_mark: | 0 | 2 | 206 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/HtmlEntities.cs#L217' title='FrozenDictionary<string, string> HtmlEntities.Read(string table)'>217</a> | 74 | 1 :heavy_check_mark: | 0 | 2 | 3 / 5 |

<a href="#HtmlEntities-class-diagram">:link: to `HtmlEntities` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="iauditgithub">
    IAuditGitHub :heavy_check_mark:
  </strong>
</summary>
<br>

- The `IAuditGitHub` contains 1 members.
- 5 total lines of source code.
- Approximately 2 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L28' title='ApiResponse IAuditGitHub.Get(string path, bool list = false)'>28</a> | 87 | 1 :heavy_check_mark: | 0 | 1 | 1 / 2 |

<a href="#IAuditGitHub-class-diagram">:link: to `IAuditGitHub` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="iissuegithub">
    IIssueGitHub :heavy_check_mark:
  </strong>
</summary>
<br>

- The `IIssueGitHub` contains 5 members.
- 13 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L42' title='void IIssueGitHub.CloseIssue(long number)'>42</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L40' title='void IIssueGitHub.Comment(long number, string body)'>40</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L36' title='long IIssueGitHub.CreateIssue(string title, string body, string label)'>36</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L38' title='void IIssueGitHub.EditIssue(long number, string body)'>38</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/SecurityAudit.cs#L34' title='long? IIssueGitHub.FindOpenIssue(string title, string label, string creator)'>34</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 1 / 0 |

<a href="#IIssueGitHub-class-diagram">:link: to `IIssueGitHub` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="iqueuegithub">
    IQueueGitHub :heavy_check_mark:
  </strong>
</summary>
<br>

- The `IQueueGitHub` contains 2 members.
- 8 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L15' title='List<JsonNode?> IQueueGitHub.CommitPulls(string sha)'>15</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 2 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleaseQueue.cs#L12' title='List<JsonNode?> IQueueGitHub.MergedPulls(string? since)'>12</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 1 / 0 |

<a href="#IQueueGitHub-class-diagram">:link: to `IQueueGitHub` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="ireleasegithub">
    IReleaseGitHub :heavy_check_mark:
  </strong>
</summary>
<br>

- The `IReleaseGitHub` contains 5 members.
- 13 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L27' title='List<JsonNode?> IReleaseGitHub.Commits(long number)'>27</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L29' title='List<JsonNode?> IReleaseGitHub.Files(long number)'>29</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L23' title='JsonNode? IReleaseGitHub.Pull(long number)'>23</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L25' title='string IReleaseGitHub.PullTitle(BigInteger number)'>25</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/ReleasePost.cs#L31' title='List<JsonNode?> IReleaseGitHub.Releases()'>31</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 1 / 0 |

<a href="#IReleaseGitHub-class-diagram">:link: to `IReleaseGitHub` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="listedreleases">
    ListedReleases :question:
  </strong>
</summary>
<br>

- The `ListedReleases` contains 0 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#ListedReleases-class-diagram">:link: to `ListedReleases` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="loadtestenv">
    LoadTestEnv :radioactive:
  </strong>
</summary>
<br>

- The `LoadTestEnv` contains 5 members.
- 70 total lines of source code.
- Approximately 33 lines of executable code.
- The highest cyclomatic complexity is 10 :radioactive:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/LoadTestEnv.cs#L41' title='string LoadTestEnv.EscapeData(string value)'>41</a> | 91 | 1 :heavy_check_mark: | 0 | 1 | 4 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/LoadTestEnv.cs#L11' title='Regex LoadTestEnv.Name'>11</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/LoadTestEnv.cs#L14' title='List<(string Name, string Value)> LoadTestEnv.Parse(string text)'>14</a> | 57 | 10 :radioactive: | 0 | 9 | 25 / 13 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/LoadTestEnv.cs#L45' title='int LoadTestEnv.Run(IEnumerable<string> args, TextWriter stdout, TextWriter stderr, Func<string, string?>? environ = null)'>45</a> | 55 | 6 :heavy_check_mark: | 0 | 10 | 31 / 17 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/LoadTestEnv.cs#L9' title='string LoadTestEnv.Usage'>9</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#LoadTestEnv-class-diagram">:link: to `LoadTestEnv` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="matrixentry">
    MatrixEntry :heavy_check_mark:
  </strong>
</summary>
<br>

- The `MatrixEntry` contains 9 members.
- 3 total lines of source code.
- Approximately 4 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L10' title='MatrixEntry.MatrixEntry(string ProjectPath, string TestName, string TestId, bool BuildBeforeTest, bool NoBuild, bool RequiresPlaywright, string Verbosity, bool UsesTestEnv = false)'>10</a> | 87 | 1 :heavy_check_mark: | 0 | 0 | 3 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L10' title='bool MatrixEntry.BuildBeforeTest'>10</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L10' title='bool MatrixEntry.NoBuild'>10</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L10' title='string MatrixEntry.ProjectPath'>10</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L10' title='bool MatrixEntry.RequiresPlaywright'>10</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L10' title='string MatrixEntry.TestId'>10</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L10' title='string MatrixEntry.TestName'>10</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L11' title='bool MatrixEntry.UsesTestEnv'>11</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/DiscoverTests.cs#L10' title='string MatrixEntry.Verbosity'>10</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |

<a href="#MatrixEntry-class-diagram">:link: to `MatrixEntry` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="node">
    Node :question:
  </strong>
</summary>
<br>

- The `Node` contains 0 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#Node-class-diagram">:link: to `Node` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="oserror">
    OsError :question:
  </strong>
</summary>
<br>

- The `OsError` contains 0 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#OsError-class-diagram">:link: to `OsError` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="otherprerror">
    OtherPrError :question:
  </strong>
</summary>
<br>

- The `OtherPrError` contains 0 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#OtherPrError-class-diagram">:link: to `OtherPrError` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="prnumberserror">
    PrNumbersError :question:
  </strong>
</summary>
<br>

- The `PrNumbersError` contains 0 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#PrNumbersError-class-diagram">:link: to `PrNumbersError` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="queuegithub">
    QueueGitHub :question:
  </strong>
</summary>
<br>

- The `QueueGitHub` contains 0 members.
- 3 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#QueueGitHub-class-diagram">:link: to `QueueGitHub` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="releasegithub">
    ReleaseGitHub :question:
  </strong>
</summary>
<br>

- The `ReleaseGitHub` contains 0 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#ReleaseGitHub-class-diagram">:link: to `ReleaseGitHub` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

<details>
<summary>
  <strong id="stat">
    Stat :question:
  </strong>
</summary>
<br>

- The `Stat` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#Stat-class-diagram">:link: to `Stat` class diagram</a>

<a href="#baseline">:top: back to Baseline</a>

</details>

</details>

<details>
<summary>
  <strong id="baseline-postreview">
    Baseline.PostReview :heavy_check_mark:
  </strong>
</summary>
<br>

The `Baseline.PostReview` namespace contains 5 named types.

- 5 named types.
- 38 total lines of source code.
- Approximately 24 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

<details>
<summary>
  <strong id="comment">
    Comment :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Comment` contains 4 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L78' title='Comment.Comment(string Path, BigInteger Line, string Body)'>78</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 2 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L78' title='string Comment.Body'>78</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L78' title='BigInteger Comment.Line'>78</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L78' title='string Comment.Path'>78</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |

<a href="#Comment-class-diagram">:link: to `Comment` class diagram</a>

<a href="#baseline-postreview">:top: back to Baseline.PostReview</a>

</details>

<details>
<summary>
  <strong id="filerow">
    FileRow :heavy_check_mark:
  </strong>
</summary>
<br>

- The `FileRow` contains 3 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L71' title='FileRow.FileRow(string Path, string Description)'>71</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L71' title='string FileRow.Description'>71</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L71' title='string FileRow.Path'>71</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |

<a href="#FileRow-class-diagram">:link: to `FileRow` class diagram</a>

<a href="#baseline-postreview">:top: back to Baseline.PostReview</a>

</details>

<details>
<summary>
  <strong id="finding">
    Finding :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Finding` contains 5 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L69' title='Finding.Finding(string Path, BigInteger Line, string Body, string? Severity)'>69</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 2 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L69' title='string Finding.Body'>69</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L69' title='BigInteger Finding.Line'>69</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L69' title='string Finding.Path'>69</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L69' title='string? Finding.Severity'>69</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |

<a href="#Finding-class-diagram">:link: to `Finding` class diagram</a>

<a href="#baseline-postreview">:top: back to Baseline.PostReview</a>

</details>

<details>
<summary>
  <strong id="report">
    Report :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Report` contains 7 members.
- 3 total lines of source code.
- Approximately 24 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L74' title='Report.Report(string? Summary = null, string? Overview = null, List<string>? Changes = null, List<FileRow>? Files = null, List<string>? Advisory = null, string? NotReviewed = null)'>74</a> | 70 | 1 :heavy_check_mark: | 0 | 3 | 3 / 12 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L75' title='List<string>? Report.Advisory'>75</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L74' title='List<string>? Report.Changes'>74</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L74' title='List<FileRow>? Report.Files'>74</a> | 100 | 0 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L75' title='string? Report.NotReviewed'>75</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L74' title='string? Report.Overview'>74</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/.github/scripts/post_claude_review.cs#L74' title='string? Report.Summary'>74</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |

<a href="#Report-class-diagram">:link: to `Report` class diagram</a>

<a href="#baseline-postreview">:top: back to Baseline.PostReview</a>

</details>

<details>
<summary>
  <strong id="review">
    Review :question:
  </strong>
</summary>
<br>

- The `Review` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#Review-class-diagram">:link: to `Review` class diagram</a>

<a href="#baseline-postreview">:top: back to Baseline.PostReview</a>

</details>

</details>

<details>
<summary>
  <strong id="baseline-postreview-tests">
    Baseline.PostReview.Tests :heavy_check_mark:
  </strong>
</summary>
<br>

The `Baseline.PostReview.Tests` namespace contains 5 named types.

- 5 named types.
- 1,125 total lines of source code.
- Approximately 232 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

<details>
<summary>
  <strong id="postclaudereviewtests-failinggh">
    PostClaudeReviewTests.FailingGh :heavy_check_mark:
  </strong>
</summary>
<br>

- The `PostClaudeReviewTests.FailingGh` contains 4 members.
- 20 total lines of source code.
- Approximately 7 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L23' title='FailingGh.FailingGh(string? script = null)'>23</a> | 74 | 2 :heavy_check_mark: | 0 | 3 | 9 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L29' title='void FailingGh.Dispose()'>29</a> | 97 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L17' title='string FailingGh.Gh'>17</a> | 97 | 2 :heavy_check_mark: | 0 | 1 | 1 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L15' title='string FailingGh.Path'>15</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |

<a href="#PostClaudeReviewTests.FailingGh-class-diagram">:link: to `PostClaudeReviewTests.FailingGh` class diagram</a>

<a href="#baseline-postreview-tests">:top: back to Baseline.PostReview.Tests</a>

</details>

<details>
<summary>
  <strong id="postclaudereviewtests-fakegithub">
    PostClaudeReviewTests.FakeGitHub :question:
  </strong>
</summary>
<br>

- The `PostClaudeReviewTests.FakeGitHub` contains 0 members.
- 3 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#PostClaudeReviewTests.FakeGitHub-class-diagram">:link: to `PostClaudeReviewTests.FakeGitHub` class diagram</a>

<a href="#baseline-postreview-tests">:top: back to Baseline.PostReview.Tests</a>

</details>

<details>
<summary>
  <strong id="postclaudereviewtests">
    PostClaudeReviewTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `PostClaudeReviewTests` contains 71 members.
- 501 total lines of source code.
- Approximately 206 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L66' title='Dictionary<string, int>? PostClaudeReviewTests.'>66</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L66' title='PostClaudeReviewTests.PostClaudeReviewTests()'>66</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L109' title='PostClaudeReviewTests.PostClaudeReviewTests(workflow , encoding  = null)'>109</a> | 87 | 1 :heavy_check_mark: | 0 | 2 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L109' title='PostClaudeReviewTests.PostClaudeReviewTests()'>109</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L109' title='PostClaudeReviewTests.PostClaudeReviewTests()'>109</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L110' title='PostClaudeReviewTests.PostClaudeReviewTests(i , i , line , in enumerate , (lines, ) , strip , (, ) )'>110</a> | 100 | 1 :heavy_check_mark: | 0 | 7 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L111' title='PostClaudeReviewTests.PostClaudeReviewTests(i , i , in range , (step, len) , (lines, ) )'>111</a> | 100 | 1 :heavy_check_mark: | 0 | 7 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L111' title='PostClaudeReviewTests.PostClaudeReviewTests()'>111</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L112' title='PostClaudeReviewTests.PostClaudeReviewTests(i , i , in range , (start, len) , (lines, ) )'>112</a> | 100 | 1 :heavy_check_mark: | 0 | 7 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L112' title='PostClaudeReviewTests.PostClaudeReviewTests()'>112</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L113' title='PostClaudeReviewTests.PostClaudeReviewTests(lines[,] )'>113</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L77' title='Func<JsonElement>? PostClaudeReviewTests.Answer'>77</a> | 100 | 2 :heavy_check_mark: | 0 | 3 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L122' title='string PostClaudeReviewTests.Body(int index = 0)'>122</a> | 82 | 1 :heavy_check_mark: | 0 | 2 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L124' title='List<JsonElement> PostClaudeReviewTests.Comments(int index = 0)'>124</a> | 82 | 1 :heavy_check_mark: | 0 | 3 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L165' title='void PostClaudeReviewTests.CreateAndUpdateReview_GhReadsNoInput_FailsWithItsExit()'>165</a> | 67 | 1 :heavy_check_mark: | 0 | 5 | 12 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L87' title='JsonElement PostClaudeReviewTests.CreateReview(BigInteger number, Review review)'>87</a> | 70 | 4 :heavy_check_mark: | 0 | 11 | 8 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L124' title='void PostClaudeReviewTests.DiffLines_FalsyPatch_IsNoPatch(string patch)'>124</a> | 79 | 1 :heavy_check_mark: | 0 | 8 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L131' title='void PostClaudeReviewTests.DiffLines_FilenameThatIsNotAString_TakesNoFinding()'>131</a> | 90 | 2 :heavy_check_mark: | 0 | 6 | 7 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L104' title='void PostClaudeReviewTests.DiffLines_MalformedListing_FailsAsThePythonDid(string file, string name, string message)'>104</a> | 74 | 1 :heavy_check_mark: | 0 | 8 | 8 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L113' title='void PostClaudeReviewTests.DiffLines_PatchOf4300Digits_IsATruthyInt()'>113</a> | 77 | 1 :heavy_check_mark: | 0 | 6 | 8 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L66' title='string? PostClaudeReviewTests.fail'>66</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L120' title='TheoryData<string> PostClaudeReviewTests.FalsyPatches'>120</a> | 88 | 2 :heavy_check_mark: | 0 | 2 | 1 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L70' title='List<JsonElement> PostClaudeReviewTests.files'>70</a> | 84 | 1 :heavy_check_mark: | 0 | 4 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L35' title='string PostClaudeReviewTests.FindingsJson(params (string Path, int Line, string Body)[] findings)'>35</a> | 94 | 1 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L37' title='string PostClaudeReviewTests.FindingsJsonWith(string summary, params (string Path, int Line, string Body)[] findings)'>37</a> | 76 | 2 :heavy_check_mark: | 0 | 5 | 7 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L108' title='True PostClaudeReviewTests.fn'>108</a> | 88 | 0 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L17' title='string PostClaudeReviewTests.Head'>17</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L140' title='void PostClaudeReviewTests.Iterate_DictOrString_IteratesItAsPythonDoes()'>140</a> | 67 | 1 :heavy_check_mark: | 0 | 5 | 8 / 8 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L106' title='import PostClaudeReviewTests.json'>106</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L30' title='JsonElement PostClaudeReviewTests.Json(string text)'>30</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L32' title='JsonElement PostClaudeReviewTests.Json(JsonNode node)'>32</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L175' title='TheoryData<string> PostClaudeReviewTests.JsonValues'>175</a> | 84 | 2 :heavy_check_mark: | 0 | 2 | 8 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L15' title='string PostClaudeReviewTests.Jwt'>15</a> | 83 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L66' title='Dictionary<string, int>? PostClaudeReviewTests.lengths'>66</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L73' title='Dictionary<string, int> PostClaudeReviewTests.lengths'>73</a> | 89 | 1 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L79' title='int? PostClaudeReviewTests.LineCount(string path, string reference)'>79</a> | 84 | 2 :heavy_check_mark: | 0 | 3 | 5 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L61' title='TheoryData<string, string> PostClaudeReviewTests.LinkErrors'>61</a> | 92 | 2 :heavy_check_mark: | 0 | 2 | 7 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L85' title='TheoryData<string, string, string> PostClaudeReviewTests.MalformedListings'>85</a> | 84 | 2 :heavy_check_mark: | 0 | 2 | 18 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L150' title='void PostClaudeReviewTests.Parse_HugeIntegerOrDeepNesting_TakesPythonsLimits()'>150</a> | 66 | 1 :heavy_check_mark: | 0 | 4 | 13 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L232' title='void PostClaudeReviewTests.ParseFindings_AnswerThatIsNotJson_NamesWhereAndQuotesNoneOfIt()'>232</a> | 66 | 1 :heavy_check_mark: | 0 | 9 | 12 / 9 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L19' title='string PostClaudeReviewTests.Patch'>19</a> | 83 | 0 :heavy_check_mark: | 0 | 1 | 9 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L75' title='List<(BigInteger Number, JsonElement Review)> PostClaudeReviewTests.Posted'>75</a> | 100 | 1 :heavy_check_mark: | 0 | 5 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L37' title='List<string> PostClaudeReviewTests.PostedStrings(FakeGitHub gh)'>37</a> | 86 | 1 :heavy_check_mark: | 0 | 5 | 3 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L28' title='string[] PostClaudeReviewTests.Prefixed'>28</a> | 78 | 0 :heavy_check_mark: | 0 | 2 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L85' title='List<JsonElement> PostClaudeReviewTests.PullFiles(BigInteger number)'>85</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L33' title='void PostClaudeReviewTests.PullFiles_GhFailsWithStderr_KeepsItOutOfTheErrorAndTheLog()'>33</a> | 59 | 2 :heavy_check_mark: | 0 | 6 | 15 / 14 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L51' title='Task PostClaudeReviewTests.PullFiles_GhWritesMuchToStderr_StillFinishes()'>51</a> | 70 | 1 :heavy_check_mark: | 0 | 5 | 11 / 6 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L106' title='import PostClaudeReviewTests.re'>106</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L68' title='Exception? PostClaudeReviewTests.ReadError'>68</a> | 100 | 2 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L105' title='string PostClaudeReviewTests.RedactInPython'>105</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L120' title='JsonElement PostClaudeReviewTests.Review(int index = 0)'>120</a> | 84 | 1 :heavy_check_mark: | 0 | 5 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L96' title='List<JsonElement> PostClaudeReviewTests.ReviewComments(BigInteger number, string reviewId)'>96</a> | 62 | 3 :heavy_check_mark: | 0 | 10 | 15 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L42' title='void PostClaudeReviewTests.Run_Credential_RedactsItEverywhereAndWarns(string token)'>42</a> | 63 | 2 :heavy_check_mark: | 0 | 8 | 17 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L59' title='void PostClaudeReviewTests.Run_CredentialInTheStructuredFields_RedactsIt()'>59</a> | 67 | 1 :heavy_check_mark: | 0 | 5 | 20 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L70' title='void PostClaudeReviewTests.Run_LinkingFailure_NamesTheErrorAsPythonDid(string thrown, string name)'>70</a> | 71 | 1 :heavy_check_mark: | 0 | 10 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L92' title='void PostClaudeReviewTests.Run_NamesShapedLooselyLikeTokens_DoesNotRedactThem(string text)'>92</a> | 76 | 1 :heavy_check_mark: | 0 | 4 | 6 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L245' title='void PostClaudeReviewTests.Run_NegativeNumber_WritesPythonsMinusInAnyCulture()'>245</a> | 49 | 1 :heavy_check_mark: | 0 | 8 | 38 / 28 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L96' title='void PostClaudeReviewTests.Run_OrdinaryText_DoesNotRedactIt()'>96</a> | 83 | 1 :heavy_check_mark: | 0 | 3 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L80' title='void PostClaudeReviewTests.Run_ReviewJobsRedactions_CountsThem()'>80</a> | 78 | 1 :heavy_check_mark: | 0 | 3 | 8 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L12' title='string PostClaudeReviewTests.Scripts'>12</a> | 88 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L185' title='Task PostClaudeReviewTests.Str_AnyJsonValue_MatchesPythonsStr(string json)'>185</a> | 63 | 2 :heavy_check_mark: | 0 | 8 | 19 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L47' title='string PostClaudeReviewTests.Structured(JsonObject? report, params (string Path, int Line, string Body, string? Severity)[] findings)'>47</a> | 63 | 4 :heavy_check_mark: | 0 | 6 | 18 / 9 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L106' title='import PostClaudeReviewTests.sys'>106</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L106' title='import PostClaudeReviewTests.textwrap'>106</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L217' title='void PostClaudeReviewTests.ThreadLinks_CommentThatCannotBeAKey_FailsAsThePythonDid(string comment, string? message)'>217</a> | 67 | 2 :heavy_check_mark: | 0 | 9 | 13 / 7 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L17' title='string[] PostClaudeReviewTests.Tokens'>17</a> | 79 | 0 :heavy_check_mark: | 0 | 1 | 8 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L34' title='TheoryData<string> PostClaudeReviewTests.TokensAndPrefixed'>34</a> | 96 | 2 :heavy_check_mark: | 0 | 2 | 1 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Port.cs#L205' title='TheoryData<string, string?> PostClaudeReviewTests.UnhashableComments'>205</a> | 89 | 2 :heavy_check_mark: | 0 | 3 | 11 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L112' title='void PostClaudeReviewTests.UpdateReview(BigInteger number, string reviewId, string body)'>112</a> | 72 | 2 :heavy_check_mark: | 0 | 7 | 7 / 5 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L76' title='List<string> PostClaudeReviewTests.Updates'>76</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.Redaction.cs#L108' title='True PostClaudeReviewTests.workflow'>108</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |

<a href="#PostClaudeReviewTests-class-diagram">:link: to `PostClaudeReviewTests` class diagram</a>

<a href="#baseline-postreview-tests">:top: back to Baseline.PostReview.Tests</a>

</details>

<details>
<summary>
  <strong id="postclaudereviewtimingtests">
    PostClaudeReviewTimingTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `PostClaudeReviewTimingTests` contains 5 members.
- 55 total lines of source code.
- Approximately 19 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTimingTests.cs#L33' title='TheoryData<string> PostClaudeReviewTimingTests.LongRedactionInput'>33</a> | 86 | 2 :heavy_check_mark: | 0 | 2 | 8 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTimingTests.cs#L14' title='TheoryData<string> PostClaudeReviewTimingTests.LongSuggestionBodies'>14</a> | 87 | 2 :heavy_check_mark: | 0 | 2 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTimingTests.cs#L53' title='void PostClaudeReviewTimingTests.Redact_PathPastTheLimit_GetsTheFullRule()'>53</a> | 73 | 1 :heavy_check_mark: | 0 | 9 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTimingTests.cs#L44' title='void PostClaudeReviewTimingTests.RedactCredentials_LongInput_TakesLinearTime(string text)'>44</a> | 76 | 1 :heavy_check_mark: | 0 | 6 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTimingTests.cs#L24' title='void PostClaudeReviewTimingTests.VetAndDefuseSuggestions_LongInput_TakesLinearTime(string body)'>24</a> | 73 | 1 :heavy_check_mark: | 0 | 5 | 10 / 5 |

<a href="#PostClaudeReviewTimingTests-class-diagram">:link: to `PostClaudeReviewTimingTests` class diagram</a>

<a href="#baseline-postreview-tests">:top: back to Baseline.PostReview.Tests</a>

</details>

<details>
<summary>
  <strong id="result">
    Result :heavy_check_mark:
  </strong>
</summary>
<br>

- The `Result` contains 5 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L127' title='Result.Result(int Code, string Out, string Err, FakeGitHub Gh)'>127</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L127' title='int Result.Code'>127</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L127' title='string Result.Err'>127</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L127' title='FakeGitHub Result.Gh'>127</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/PostClaudeReview/PostClaudeReviewTests.cs#L127' title='string Result.Out'>127</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |

<a href="#Result-class-diagram">:link: to `Result` class diagram</a>

<a href="#baseline-postreview-tests">:top: back to Baseline.PostReview.Tests</a>

</details>

</details>

<details>
<summary>
  <strong id="baseline-tests">
    Baseline.Tests :exploding_head:
  </strong>
</summary>
<br>

The `Baseline.Tests` namespace contains 26 named types.

- 26 named types.
- 8,813 total lines of source code.
- Approximately 3,964 lines of executable code.
- The highest cyclomatic complexity is 28 :exploding_head:.

<details>
<summary>
  <strong id="backfillblogpoststests">
    BackfillBlogPostsTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `BackfillBlogPostsTests` contains 32 members.
- 305 total lines of source code.
- Approximately 135 lines of executable code.
- The highest cyclomatic complexity is 3 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L101' title='string BackfillBlogPostsTests.BlogDir(string root)'>101</a> | 95 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L279' title='Inputs BackfillBlogPostsTests.CallMain(string[] argv, Dictionary<string, string>? environment = null)'>279</a> | 68 | 2 :heavy_check_mark: | 0 | 4 | 8 / 7 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L303' title='int BackfillBlogPostsTests.Calls'>303</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L288' title='void BackfillBlogPostsTests.Command_Inputs_PassesThemToRun()'>288</a> | 66 | 1 :heavy_check_mark: | 0 | 6 | 12 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L17' title='void BackfillBlogPostsTests.Dispose()'>17</a> | 97 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L105' title='List<BigInteger> BackfillBlogPostsTests.List(params long[] numbers)'>105</a> | 90 | 1 :heavy_check_mark: | 0 | 5 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L85' title='string BackfillBlogPostsTests.MakeRepo(string root)'>85</a> | 73 | 1 :heavy_check_mark: | 0 | 1 | 9 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L138' title='void BackfillBlogPostsTests.ParsePrNumbers_NonNumericEntry_Throws()'>138</a> | 93 | 1 :heavy_check_mark: | 0 | 5 | 5 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L127' title='void BackfillBlogPostsTests.ParsePrNumbers_Text_ReturnsTheNumbersOrNull(string? text, long[]? expected)'>127</a> | 78 | 2 :heavy_check_mark: | 0 | 8 | 11 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L98' title='List<string> BackfillBlogPostsTests.Posts(string root)'>98</a> | 86 | 1 :heavy_check_mark: | 0 | 4 | 2 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L116' title='TheoryData<string?, long[]?> BackfillBlogPostsTests.PrNumbers'>116</a> | 89 | 2 :heavy_check_mark: | 0 | 3 | 8 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L83' title='string BackfillBlogPostsTests.Read(string path)'>83</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L95' title='SortedDictionary<string, string> BackfillBlogPostsTests.ReadAll(string root)'>95</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L19' title='JsonObject BackfillBlogPostsTests.Release(string tag, long? pr, string published = "2026-09-20T10:00:00Z")'>19</a> | 76 | 2 :heavy_check_mark: | 0 | 3 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L305' title='List<JsonNode?> BackfillBlogPostsTests.Releases()'>305</a> | 73 | 2 :heavy_check_mark: | 0 | 7 | 6 / 5 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L12' title='string BackfillBlogPostsTests.Repo'>12</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L112' title='List<BigInteger> BackfillBlogPostsTests.Run(string root, IReleaseGitHub gh, bool regenerate = false, string? apiKey = null, UrlOpen? urlopen = null, ISet<BigInteger>? waitFor = null, Action<int>? sleep = null, TextWriter? log = null)'>112</a> | 63 | 3 :heavy_check_mark: | 0 | 9 | 3 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L206' title='void BackfillBlogPostsTests.Run_DependabotRelease_WritesItsPostWithoutASummary()'>206</a> | 63 | 1 :heavy_check_mark: | 0 | 7 | 15 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L178' title='void BackfillBlogPostsTests.Run_MissingPosts_WritesThemWithTheExistingTags()'>178</a> | 53 | 2 :heavy_check_mark: | 0 | 11 | 27 / 20 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L235' title='void BackfillBlogPostsTests.Run_NoMissingPosts_StillCopiesAnEditedReadmeToDocs()'>235</a> | 61 | 1 :heavy_check_mark: | 0 | 12 | 20 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L256' title='void BackfillBlogPostsTests.Run_Regenerate_ReplacesOldFormatPosts()'>256</a> | 66 | 1 :heavy_check_mark: | 0 | 11 | 12 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L269' title='void BackfillBlogPostsTests.Run_RegenerateTwice_ChangesNothing()'>269</a> | 71 | 1 :heavy_check_mark: | 0 | 12 | 9 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L222' title='void BackfillBlogPostsTests.Run_SecondRunWithoutRegenerate_ChangesNothing()'>222</a> | 67 | 1 :heavy_check_mark: | 0 | 12 | 12 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L109' title='List<(BigInteger, string)> BackfillBlogPostsTests.Select(string blogDir, bool regenerate = false, ISet<BigInteger>? only = null)'>109</a> | 72 | 1 :heavy_check_mark: | 0 | 10 | 2 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L107' title='List<(BigInteger, string)> BackfillBlogPostsTests.Selected(params (long Pr, string Tag)[] pairs)'>107</a> | 88 | 1 :heavy_check_mark: | 0 | 6 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L170' title='void BackfillBlogPostsTests.SelectReleases_PostForPr1_DoesNotCountForPr10()'>170</a> | 77 | 1 :heavy_check_mark: | 0 | 7 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L162' title='void BackfillBlogPostsTests.SelectReleases_PrNumbersGiven_LimitsTheSelectionToThem()'>162</a> | 76 | 1 :heavy_check_mark: | 0 | 6 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L153' title='void BackfillBlogPostsTests.SelectReleases_Regenerate_SelectsEveryReleaseWithASourcePr()'>153</a> | 72 | 1 :heavy_check_mark: | 0 | 7 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L144' title='void BackfillBlogPostsTests.SelectReleases_ReleasesWithoutAPost_SelectsThemOldestFirst()'>144</a> | 73 | 1 :heavy_check_mark: | 0 | 7 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L103' title='HashSet<BigInteger> BackfillBlogPostsTests.Set(params long[] numbers)'>103</a> | 90 | 1 :heavy_check_mark: | 0 | 5 | 1 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L15' title='string BackfillBlogPostsTests.tmp'>15</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L77' title='void BackfillBlogPostsTests.Write(string path, string text)'>77</a> | 90 | 1 :heavy_check_mark: | 0 | 1 | 5 / 2 |

<a href="#BackfillBlogPostsTests-class-diagram">:link: to `BackfillBlogPostsTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="checkcentralpinstests">
    CheckCentralPinsTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `CheckCentralPinsTests` contains 152 members.
- 1,867 total lines of source code.
- Approximately 894 lines of executable code.
- The highest cyclomatic complexity is 6 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L651' title='void CheckCentralPinsTests.Caps_Defaults_AreTheDocumentedOnes()'>651</a> | 68 | 1 :heavy_check_mark: | 0 | 5 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L40' title='string CheckCentralPinsTests.Central(string root, string items, string properties = null, string folder = "", string name = "Directory.Packages.props")'>40</a> | 71 | 1 :heavy_check_mark: | 0 | 1 | 2 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L54' title='Findings CheckCentralPinsTests.Check(string root, Caps? caps = null, Files? files = null)'>54</a> | 76 | 1 :heavy_check_mark: | 0 | 6 | 1 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L509' title='void CheckCentralPinsTests.Check_EachKindOfReference_CountsIt(string element)'>509</a> | 67 | 1 :heavy_check_mark: | 0 | 4 | 12 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L577' title='void CheckCentralPinsTests.Check_FileInAnyEncodingMsbuildReads_ReadsIt(string encoding, string prefix)'>577</a> | 64 | 1 :heavy_check_mark: | 0 | 6 | 21 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L542' title='void CheckCentralPinsTests.Check_FileThatIsNotMsbuild_DoesNotReadIt(string name)'>542</a> | 66 | 1 :heavy_check_mark: | 0 | 4 | 13 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L474' title='void CheckCentralPinsTests.Check_GroupHeadingComment_IsNoReason()'>474</a> | 80 | 1 :heavy_check_mark: | 0 | 3 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L739' title='void CheckCentralPinsTests.Check_IdOverMaxIdCharacters_CannotBeRead(int extra, bool readable)'>739</a> | 64 | 2 :heavy_check_mark: | 0 | 7 | 12 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L496' title='void CheckCentralPinsTests.Check_IdsInDifferentCase_MatchThem()'>496</a> | 78 | 1 :heavy_check_mark: | 0 | 3 | 10 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L408' title='void CheckCentralPinsTests.Check_IncludeWithSeveralIds_ReadsEachId()'>408</a> | 75 | 1 :heavy_check_mark: | 0 | 3 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L273' title='void CheckCentralPinsTests.Check_LaterFalseAfterTrue_StaysOn(bool split)'>273</a> | 61 | 2 :heavy_check_mark: | 0 | 8 | 22 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L724' title='void CheckCentralPinsTests.Check_LengthBound_TakesEachPropertysLongestValue()'>724</a> | 69 | 1 :heavy_check_mark: | 0 | 6 | 11 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L328' title='void CheckCentralPinsTests.Check_LiteralSettingOfAnyLength_ComparesItAsWritten(int extra)'>328</a> | 65 | 1 :heavy_check_mark: | 0 | 10 | 14 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L303' title='void CheckCentralPinsTests.Check_LiteralTrueElsewhere_SettlesItAndNamesNoSetting()'>303</a> | 73 | 1 :heavy_check_mark: | 0 | 7 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L551' title='void CheckCentralPinsTests.Check_MsbuildSdk_CountsAsAReference()'>551</a> | 71 | 1 :heavy_check_mark: | 0 | 3 | 11 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L711' title='void CheckCentralPinsTests.Check_NameGrowingPastMaxValueCharacters_IsNotBuilt(int extra, bool readable)'>711</a> | 61 | 1 :heavy_check_mark: | 0 | 7 | 15 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L427' title='void CheckCentralPinsTests.Check_NestedCentralFileInAnyCase_ChecksIt()'>427</a> | 74 | 1 :heavy_check_mark: | 0 | 7 | 7 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1046' title='void CheckCentralPinsTests.Check_NestedGlobalJson_CountsIt()'>1,046</a> | 79 | 1 :heavy_check_mark: | 0 | 3 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L618' title='void CheckCentralPinsTests.Check_PinBuiltFromAProperty_ResolvesIt()'>618</a> | 79 | 1 :heavy_check_mark: | 0 | 3 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L400' title='void CheckCentralPinsTests.Check_PinListedTwice_ReportsItOnce()'>400</a> | 80 | 1 :heavy_check_mark: | 0 | 3 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L417' title='void CheckCentralPinsTests.Check_PinUnderChooseOrAConditionedItemGroup_ChecksIt()'>417</a> | 78 | 1 :heavy_check_mark: | 0 | 3 | 9 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L440' title='void CheckCentralPinsTests.Check_PinWithAReasonCommentRightBeforeIt_KeepsIt(string comment)'>440</a> | 71 | 1 :heavy_check_mark: | 0 | 4 | 13 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1792' title='void CheckCentralPinsTests.Check_ProblemsInSeveralFolders_ComeInOsWalkOrder()'>1,792</a> | 62 | 1 :heavy_check_mark: | 0 | 8 | 18 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L563' title='void CheckCentralPinsTests.Check_ProjectWithTheLegacyNamespaceOrAPrefix_ReadsIt()'>563</a> | 75 | 1 :heavy_check_mark: | 0 | 3 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L778' title='void CheckCentralPinsTests.Check_PropertyHoldingAList_ResolvesToEachId()'>778</a> | 74 | 1 :heavy_check_mark: | 0 | 3 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L766' title='void CheckCentralPinsTests.Check_PropertySetAnywhereInAnyForm_ReadsIt(string group)'>766</a> | 63 | 1 :heavy_check_mark: | 0 | 8 | 16 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L695' title='void CheckCentralPinsTests.Check_PropertyValueOverMaxValueCharacters_CannotBeRead(int extra, bool readable)'>695</a> | 63 | 2 :heavy_check_mark: | 0 | 8 | 15 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L749' title='void CheckCentralPinsTests.Check_PropertyValues_CountsThemBeforeSorting()'>749</a> | 63 | 2 :heavy_check_mark: | 0 | 9 | 11 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L607' title='void CheckCentralPinsTests.Check_PropertyWithSeveralValues_ResolvesToEach()'>607</a> | 69 | 1 :heavy_check_mark: | 0 | 3 | 10 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L449' title='void CheckCentralPinsTests.Check_ReasonComment_CoversOnlyThePinRightAfterIt()'>449</a> | 80 | 1 :heavy_check_mark: | 0 | 3 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L457' title='void CheckCentralPinsTests.Check_ReasonCommentSeparatedByAnElement_IsNoReason()'>457</a> | 80 | 1 :heavy_check_mark: | 0 | 3 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L486' title='void CheckCentralPinsTests.Check_ReasonCommentWithoutAReason_IsNoReason(string comment)'>486</a> | 70 | 1 :heavy_check_mark: | 0 | 4 | 11 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1853' title='void CheckCentralPinsTests.Check_ReasonMarkerWithNonAsciiCaseFolds_ReadsItInAsciiAlone()'>1,853</a> | 79 | 1 :heavy_check_mark: | 0 | 3 | 10 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L597' title='void CheckCentralPinsTests.Check_ReferenceBuiltFromAProperty_ResolvesIt()'>597</a> | 72 | 1 :heavy_check_mark: | 0 | 3 | 11 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L528' title='void CheckCentralPinsTests.Check_ReferenceInAnyMsbuildFile_CountsIt(string suffix)'>528</a> | 61 | 1 :heavy_check_mark: | 0 | 4 | 18 / 13 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L672' title='void CheckCentralPinsTests.Check_ReferencePastMaxExpansionsCombinations_CannotBeRead(int count, bool readable)'>672</a> | 72 | 1 :heavy_check_mark: | 0 | 7 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1090' title='void CheckCentralPinsTests.Check_RestoreAndBuildOutputFolders_SkipsThem()'>1,090</a> | 69 | 2 :heavy_check_mark: | 0 | 3 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L364' title='void CheckCentralPinsTests.Check_SelfReferencingSetting_CountsAsOn()'>364</a> | 71 | 1 :heavy_check_mark: | 0 | 7 | 9 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L342' title='void CheckCentralPinsTests.Check_SettingEmptyOrResolvingToNothing_IsOffWithNoNotice(string properties)'>342</a> | 70 | 1 :heavy_check_mark: | 0 | 11 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L206' title='void CheckCentralPinsTests.Check_SettingFromAPropertySetToAnythingElse_IsOff()'>206</a> | 70 | 1 :heavy_check_mark: | 0 | 9 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L192' title='void CheckCentralPinsTests.Check_SettingFromAPropertySetToTrue_IsOn(string value)'>192</a> | 64 | 1 :heavy_check_mark: | 0 | 11 | 15 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L217' title='void CheckCentralPinsTests.Check_SettingFromAPropertyWithTrueAmongItsValues_IsOn()'>217</a> | 68 | 1 :heavy_check_mark: | 0 | 7 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L352' title='void CheckCentralPinsTests.Check_SettingMixingProperties_ResolvesItWhole()'>352</a> | 68 | 1 :heavy_check_mark: | 0 | 7 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L376' title='void CheckCentralPinsTests.Check_SettingPastMaxExpansions_CountsAsOn(int count, bool readable)'>376</a> | 64 | 1 :heavy_check_mark: | 0 | 8 | 12 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L680' title='void CheckCentralPinsTests.Check_SeveralProperties_MultiplyTheCombinations()'>680</a> | 67 | 1 :heavy_check_mark: | 0 | 6 | 11 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L178' title='void CheckCentralPinsTests.Check_TransitivePinningInDirectoryBuildProps_CountsIt()'>178</a> | 69 | 1 :heavy_check_mark: | 0 | 7 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L157' title='void CheckCentralPinsTests.Check_TransitivePinningSetting_IgnoresCaseAndSpaces(string value)'>157</a> | 73 | 1 :heavy_check_mark: | 0 | 6 | 11 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L294' title='void CheckCentralPinsTests.Check_TrueInTheSameFileAsAnUnreadableSetting_SettlesIt()'>294</a> | 76 | 1 :heavy_check_mark: | 0 | 7 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L465' title='void CheckCentralPinsTests.Check_TwoCommentsBeforeAPin_CountsOnlyTheLast()'>465</a> | 80 | 1 :heavy_check_mark: | 0 | 3 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L643' title='void CheckCentralPinsTests.Check_UnreadablePin_LeavesItAlone()'>643</a> | 85 | 1 :heavy_check_mark: | 0 | 3 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L234' title='void CheckCentralPinsTests.Check_UnreadableSetting_CountsAsOnAndIsNamed(string value)'>234</a> | 59 | 2 :heavy_check_mark: | 0 | 11 | 20 / 13 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L263' title='void CheckCentralPinsTests.Check_UnreadableSettingSetOften_IsNamedOnce()'>263</a> | 77 | 1 :heavy_check_mark: | 0 | 7 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L788' title='void CheckCentralPinsTests.Check_ValueSplitAcrossManyChunks_ReadsItWhole()'>788</a> | 82 | 1 :heavy_check_mark: | 0 | 5 | 9 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1768' title='void CheckCentralPinsTests.CiWorkflow_BuildJob_RunsTheCheckAfterSetupDotnetAndBeforeRestore()'>1,768</a> | 54 | 3 :heavy_check_mark: | 0 | 10 | 23 / 17 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L17' title='string CheckCentralPinsTests.Command'>17</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L24' title='Caps CheckCentralPinsTests.Defaults'>24</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L22' title='void CheckCentralPinsTests.Dispose()'>22</a> | 97 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L338' title='TheoryData<string> CheckCentralPinsTests.EmptySettings'>338</a> | 88 | 2 :heavy_check_mark: | 0 | 3 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1740' title='void CheckCentralPinsTests.EscapeDataAndEscapeProperty_SpecialCharacters_EscapesThemAsTheRunnerDoes()'>1,740</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L661' title='void CheckCentralPinsTests.Expansions(int count)'>661</a> | 74 | 1 :heavy_check_mark: | 0 | 1 | 7 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L950' title='void CheckCentralPinsTests.GlobalJsonSdks_LongSdkName_LeavesItOutAndCountsEachAsAnId()'>950</a> | 69 | 1 :heavy_check_mark: | 0 | 8 | 9 / 5 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1646' title='string CheckCentralPinsTests.Hostile'>1,646</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L940' title='void CheckCentralPinsTests.Ids_AbsentEmptyOrListValue_CountsEachEntryAgainstTheIdsBudget(string? value, int cost)'>940</a> | 68 | 1 :heavy_check_mark: | 0 | 7 | 13 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L68' title='List<string> CheckCentralPinsTests.Lines(string text)'>68</a> | 95 | 1 :heavy_check_mark: | 0 | 4 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1173' title='void CheckCentralPinsTests.MakeFifo(string path)'>1,173</a> | 95 | 1 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1831' title='void CheckCentralPinsTests.Open_SymlinkOrFifo_FollowsNoSymlinkAndWaitsOnNoFifo()'>1,831</a> | 59 | 1 :heavy_check_mark: | 0 | 5 | 21 / 14 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L51' title='CentralPins CheckCentralPinsTests.Pins(Caps? caps = null, Files? files = null, string? actions = null)'>51</a> | 70 | 2 :heavy_check_mark: | 0 | 5 | 3 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1669' title='void CheckCentralPinsTests.Printable_TextOverMaxPrinted_CutsIt(int extra, bool cut)'>1,669</a> | 71 | 2 :heavy_check_mark: | 0 | 7 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L43' title='string CheckCentralPinsTests.Project(string root, string relative, string body, string sdk = "Microsoft.NET.Sdk")'>43</a> | 81 | 1 :heavy_check_mark: | 0 | 1 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1864' title='void CheckCentralPinsTests.PyLen_AstralAndLoneSurrogates_CountsCodePoints()'>1,864</a> | 67 | 1 :heavy_check_mark: | 0 | 6 | 12 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1259' title='Stand CheckCentralPinsTests.Regular(string path)'>1,259</a> | 83 | 2 :heavy_check_mark: | 0 | 5 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L59' title='(int Code, string Out, string Err) CheckCentralPinsTests.Run(string root, Caps? caps = null, Files? files = null, string? actions = null)'>59</a> | 66 | 1 :heavy_check_mark: | 0 | 7 | 7 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L960' title='void CheckCentralPinsTests.Run_Combinations_CountAgainstTheRunsBudgetOncePerName()'>960</a> | 64 | 1 :heavy_check_mark: | 0 | 7 | 14 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1596' title='void CheckCentralPinsTests.Run_DescriptorRead_ClosesItOnce()'>1,596</a> | 72 | 1 :heavy_check_mark: | 0 | 9 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1569' title='void CheckCentralPinsTests.Run_DescriptorRefusedAfterFstat_ClosesIt()'>1,569</a> | 69 | 1 :heavy_check_mark: | 0 | 8 | 14 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1582' title='void CheckCentralPinsTests.Run_DescriptorWhoseFstatFails_ClosesIt()'>1,582</a> | 64 | 1 :heavy_check_mark: | 0 | 14 | 13 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1134' title='void CheckCentralPinsTests.Run_DoctypeOrEntityDeclaration_RefusesIt()'>1,134</a> | 67 | 1 :heavy_check_mark: | 0 | 7 | 14 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L125' title='void CheckCentralPinsTests.Run_EveryPinReferenced_Passes()'>125</a> | 77 | 1 :heavy_check_mark: | 0 | 6 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L871' title='void CheckCentralPinsTests.Run_ExactlyMaxShownLines_PrintsAllWithoutAMoreLine()'>871</a> | 70 | 1 :heavy_check_mark: | 0 | 7 | 10 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1186' title='void CheckCentralPinsTests.Run_Fifo_DoesNotReadIt()'>1,186</a> | 72 | 1 :heavy_check_mark: | 0 | 6 | 11 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1219' title='void CheckCentralPinsTests.Run_FileGrownPastMaxBytesSinceLstat_DoesNotReadIt()'>1,219</a> | 70 | 1 :heavy_check_mark: | 0 | 8 | 11 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1013' title='void CheckCentralPinsTests.Run_FileInAnEncodingDotnetCannotDecode_SkipsIt(string encoding)'>1,013</a> | 63 | 1 :heavy_check_mark: | 0 | 8 | 16 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L993' title='void CheckCentralPinsTests.Run_FileNestedFarDeeper_SkipsItWithoutCrashing()'>993</a> | 64 | 1 :heavy_check_mark: | 0 | 7 | 15 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L980' title='void CheckCentralPinsTests.Run_FileNestedOverMaxDepth_SkipsIt(int depth, bool read)'>980</a> | 62 | 2 :heavy_check_mark: | 0 | 8 | 17 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1201' title='void CheckCentralPinsTests.Run_FileOverMaxBytes_DoesNotReadIt(int extra, bool read)'>1,201</a> | 60 | 2 :heavy_check_mark: | 0 | 9 | 17 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1809' title='void CheckCentralPinsTests.Run_FileVanishedSinceTheWalk_CannotBeRead()'>1,809</a> | 65 | 2 :heavy_check_mark: | 0 | 10 | 12 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1609' title='void CheckCentralPinsTests.Run_GithubActions_WritesAnErrorAnnotationNamingTheFile()'>1,609</a> | 72 | 1 :heavy_check_mark: | 0 | 4 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1625' title='void CheckCentralPinsTests.Run_GithubActionsOtherThanTrue_WritesPlainLines(string value)'>1,625</a> | 72 | 1 :heavy_check_mark: | 0 | 4 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1696' title='void CheckCentralPinsTests.Run_GlobalJsonAtItsCap_ReadsIt()'>1,696</a> | 67 | 1 :heavy_check_mark: | 0 | 9 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1231' title='void CheckCentralPinsTests.Run_GlobalJsonGrownPastItsCapSinceLstat_SkipsIt()'>1,231</a> | 67 | 1 :heavy_check_mark: | 0 | 8 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1035' title='void CheckCentralPinsTests.Run_GlobalJsonMsbuildSdksInAnyHostForm_CountsThem(string text)'>1,035</a> | 63 | 1 :heavy_check_mark: | 0 | 9 | 19 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1726' title='void CheckCentralPinsTests.Run_GlobalJsonOverItsCap_SkipsItWithoutOpeningIt()'>1,726</a> | 63 | 2 :heavy_check_mark: | 0 | 12 | 13 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1075' title='void CheckCentralPinsTests.Run_GlobalJsonTheHostCannotRead_SkipsItWithANotice(string data)'>1,075</a> | 65 | 1 :heavy_check_mark: | 0 | 8 | 16 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1059' title='void CheckCentralPinsTests.Run_GlobalJsonWithoutMsbuildSdks_NamesNone(string text)'>1,059</a> | 65 | 1 :heavy_check_mark: | 0 | 8 | 15 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1658' title='void CheckCentralPinsTests.Run_IdWithTerminalControls_CannotMoveTheTerminal()'>1,658</a> | 83 | 1 :heavy_check_mark: | 0 | 6 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L925' title='void CheckCentralPinsTests.Run_ListEntriesAndResolvedIds_CountAgainstTheIdsBudget(string include, int used)'>925</a> | 67 | 1 :heavy_check_mark: | 0 | 7 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1551' title='void CheckCentralPinsTests.Run_LongNameOrPath_CutsItWhereItIsPrinted()'>1,551</a> | 66 | 1 :heavy_check_mark: | 0 | 6 | 15 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1121' title='void CheckCentralPinsTests.Run_MalformedFile_OnlyMakesTheCheckStricter()'>1,121</a> | 70 | 1 :heavy_check_mark: | 0 | 7 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1329' title='void CheckCentralPinsTests.Run_MalformedFileNamingPinsOrTheSetting_Fails(string body, string encoding)'>1,329</a> | 61 | 2 :heavy_check_mark: | 0 | 10 | 18 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1108' title='void CheckCentralPinsTests.Run_MalformedFileWithPinningOff_SkipsItWithANotice(string data)'>1,108</a> | 65 | 1 :heavy_check_mark: | 0 | 8 | 16 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L857' title='void CheckCentralPinsTests.Run_ManyLinesOfAKind_PrintsAtMostMaxShown()'>857</a> | 66 | 1 :heavy_check_mark: | 0 | 7 | 13 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1517' title='void CheckCentralPinsTests.Run_ManyNoticesAndErrors_PrintsAtMostMaxShown(string kind, string setup)'>1,517</a> | 55 | 6 :heavy_check_mark: | 0 | 10 | 24 / 15 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1709' title='void CheckCentralPinsTests.Run_MoreThanMaxGlobalJsonFiles_ReadsOnlyTheFirst()'>1,709</a> | 63 | 2 :heavy_check_mark: | 0 | 9 | 16 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L146' title='void CheckCentralPinsTests.Run_NoCentralPackageManagement_Passes()'>146</a> | 83 | 1 :heavy_check_mark: | 0 | 6 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1262' title='void CheckCentralPinsTests.Run_PathThatBecameAFifoAfterLstat_DoesNotReadIt()'>1,262</a> | 70 | 1 :heavy_check_mark: | 0 | 7 | 13 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1276' title='void CheckCentralPinsTests.Run_PathThatBecameASymlinkAfterLstat_DoesNotFollowIt()'>1,276</a> | 64 | 1 :heavy_check_mark: | 0 | 8 | 20 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L108' title='void CheckCentralPinsTests.Run_PinNoProjectReferences_ReportsIt()'>108</a> | 64 | 1 :heavy_check_mark: | 0 | 7 | 18 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L798' title='void CheckCentralPinsTests.Run_PinResolvingToSeveralIds_ReportsEachUnreferencedIdInOrder()'>798</a> | 68 | 1 :heavy_check_mark: | 0 | 7 | 13 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L888' title='void CheckCentralPinsTests.Run_RepoBiggerThanTheRunsBudget_Fails(string cap, string kind)'>888</a> | 53 | 2 :heavy_check_mark: | 0 | 12 | 40 / 18 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1344' title='void CheckCentralPinsTests.Run_RootIsNotAFolder_Fails()'>1,344</a> | 79 | 1 :heavy_check_mark: | 0 | 4 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L387' title='void CheckCentralPinsTests.Run_SettingPastTheRunsBudget_DoesNotPass()'>387</a> | 67 | 1 :heavy_check_mark: | 0 | 7 | 12 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L836' title='void CheckCentralPinsTests.Run_SeveralProblems_ReportsThemInOrder()'>836</a> | 60 | 2 :heavy_check_mark: | 0 | 10 | 20 / 12 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1502' title='void CheckCentralPinsTests.Run_SkippedFileWhenEveryPinResolves_StaysANotice()'>1,502</a> | 69 | 1 :heavy_check_mark: | 0 | 7 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1441' title='void CheckCentralPinsTests.Run_SkippedFileWithAnUnresolvablePin_Fails()'>1,441</a> | 67 | 1 :heavy_check_mark: | 0 | 7 | 14 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1456' title='void CheckCentralPinsTests.Run_SkippedFileWithAPinBuiltFromAProperty_Fails()'>1,456</a> | 69 | 1 :heavy_check_mark: | 0 | 7 | 13 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1475' title='void CheckCentralPinsTests.Run_SkippedFileWithAPinNoFileCanMakeReadable_StaysANotice(string pin)'>1,475</a> | 64 | 1 :heavy_check_mark: | 0 | 8 | 17 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1490' title='void CheckCentralPinsTests.Run_SkippedFileWithoutPinningOrForAKeptPin_StaysANotice(string properties, string items)'>1,490</a> | 67 | 1 :heavy_check_mark: | 0 | 8 | 13 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1311' title='void CheckCentralPinsTests.Run_SymlinkedCentralFile_Fails()'>1,311</a> | 67 | 1 :heavy_check_mark: | 0 | 7 | 13 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1378' title='void CheckCentralPinsTests.Run_SymlinkedFolder_Fails()'>1,378</a> | 69 | 1 :heavy_check_mark: | 0 | 7 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1149' title='void CheckCentralPinsTests.Run_SymlinkedOrDanglingFile_DoesNotFollowIt()'>1,149</a> | 61 | 2 :heavy_check_mark: | 0 | 7 | 23 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L169' title='void CheckCentralPinsTests.Run_TransitivePinningOtherThanTrue_TreatsItAsOff(string value)'>169</a> | 73 | 1 :heavy_check_mark: | 0 | 7 | 11 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1409' title='void CheckCentralPinsTests.Run_UncheckableFile_EndsTheReportAfterThePins()'>1,409</a> | 66 | 1 :heavy_check_mark: | 0 | 10 | 14 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1426' title='void CheckCentralPinsTests.Run_UncheckableFile_NeverReportsAPass(string properties, string items)'>1,426</a> | 62 | 1 :heavy_check_mark: | 0 | 10 | 16 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1393' title='void CheckCentralPinsTests.Run_UncheckableFileWithWarnings_StillFails()'>1,393</a> | 64 | 1 :heavy_check_mark: | 0 | 10 | 17 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1356' title='void CheckCentralPinsTests.Run_UnlistableFolder_Fails()'>1,356</a> | 69 | 1 :heavy_check_mark: | 0 | 8 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1369' title='void CheckCentralPinsTests.Run_UnlistableRoot_Fails()'>1,369</a> | 78 | 1 :heavy_check_mark: | 0 | 8 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1299' title='void CheckCentralPinsTests.Run_UnreadableCentralFile_Fails()'>1,299</a> | 75 | 1 :heavy_check_mark: | 0 | 7 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1244' title='void CheckCentralPinsTests.Run_UnreadableFile_FailsAndSaysWhy()'>1,244</a> | 64 | 2 :heavy_check_mark: | 0 | 12 | 14 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L630' title='void CheckCentralPinsTests.Run_UnreadableReference_TurnsTheReportIntoWarnings(string reference)'>630</a> | 63 | 1 :heavy_check_mark: | 0 | 8 | 16 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L812' title='void CheckCentralPinsTests.Run_UnreadableReferences_ListsEachOnceInOrder()'>812</a> | 73 | 1 :heavy_check_mark: | 0 | 8 | 10 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L250' title='void CheckCentralPinsTests.Run_UnreadableSettingWithEveryPinReferenced_Passes()'>250</a> | 69 | 1 :heavy_check_mark: | 0 | 7 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L134' title='void CheckCentralPinsTests.Run_UnreferencedPinWithoutTransitivePinning_Passes()'>134</a> | 74 | 1 :heavy_check_mark: | 0 | 7 | 11 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L66' title='string CheckCentralPinsTests.RunCi(string root, Caps? caps = null)'>66</a> | 83 | 1 :heavy_check_mark: | 0 | 3 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1649' title='void CheckCentralPinsTests.RunCi_Id_CannotStartAWorkflowCommand()'>1,649</a> | 83 | 1 :heavy_check_mark: | 0 | 3 | 8 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1540' title='void CheckCentralPinsTests.RunCi_LongPath_CutsItInTheFileProperty()'>1,540</a> | 77 | 1 :heavy_check_mark: | 0 | 3 | 10 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1748' title='void CheckCentralPinsTests.RunCi_PathWithALineBreak_CannotStartALineInTheFileProperty()'>1,748</a> | 83 | 1 :heavy_check_mark: | 0 | 3 | 8 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1757' title='void CheckCentralPinsTests.RunCi_PathWithSeparators_CannotBreakTheFileProperty()'>1,757</a> | 83 | 1 :heavy_check_mark: | 0 | 3 | 8 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L823' title='void CheckCentralPinsTests.RunCi_UnreadableReference_CannotStartAWorkflowCommand()'>823</a> | 68 | 1 :heavy_check_mark: | 0 | 4 | 12 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L313' title='void CheckCentralPinsTests.RunCi_UnreadableSetting_CannotStartAWorkflowCommand()'>313</a> | 74 | 1 :heavy_check_mark: | 0 | 3 | 10 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1633' title='void CheckCentralPinsTests.RunCi_WarningsAndNotices_WritesThemAsAnnotations()'>1,633</a> | 69 | 1 :heavy_check_mark: | 0 | 3 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1183' title='(int Code, string Out, string Err) CheckCentralPinsTests.RunWithin(string root, Files? files = null, Caps? caps = null)'>1,183</a> | 74 | 1 :heavy_check_mark: | 0 | 4 | 1 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L47' title='string CheckCentralPinsTests.Setting(string value, params (string Name, string Text)[] others)'>47</a> | 86 | 1 :heavy_check_mark: | 0 | 2 | 3 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1216' title='Stand CheckCentralPinsTests.Small(string path)'>1,216</a> | 83 | 2 :heavy_check_mark: | 0 | 5 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1822' title='void CheckCentralPinsTests.StrError_OsExceptions_GivesTheirStrerror()'>1,822</a> | 77 | 1 :heavy_check_mark: | 0 | 5 | 8 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L20' title='string CheckCentralPinsTests.tmp'>20</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L16' title='string CheckCentralPinsTests.Transitive'>16</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1353' title='Stand CheckCentralPinsTests.Unlistable(string folder)'>1,353</a> | 84 | 2 :heavy_check_mark: | 0 | 6 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L56' title='List<string> CheckCentralPinsTests.Unreferenced(string root)'>56</a> | 86 | 1 :heavy_check_mark: | 0 | 8 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1176' title='T CheckCentralPinsTests.Within<T>(Func<T> work)'>1,176</a> | 81 | 1 :heavy_check_mark: | 0 | 2 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L1689' title='void CheckCentralPinsTests.WithoutComments_CommentsAndTrailingCommas_StripsThemAsTheHostDoes(string text, string expected)'>1,689</a> | 61 | 1 :heavy_check_mark: | 0 | 3 | 18 / 13 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L26' title='string CheckCentralPinsTests.Write(string path, string text)'>26</a> | 85 | 1 :heavy_check_mark: | 0 | 1 | 6 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L33' title='string CheckCentralPinsTests.WriteBytes(string path, byte[] data)'>33</a> | 85 | 1 :heavy_check_mark: | 0 | 1 | 6 / 3 |

<a href="#CheckCentralPinsTests-class-diagram">:link: to `CheckCentralPinsTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="checkcentralpinstimingtests">
    CheckCentralPinsTimingTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `CheckCentralPinsTimingTests` contains 4 members.
- 50 total lines of source code.
- Approximately 26 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTimingTests.cs#L39' title='void CheckCentralPinsTimingTests.Check_GlobalJsonAtItsCap_ReadsItInBoundedTimeAndMemory(string piece, int count)'>39</a> | 56 | 2 :heavy_check_mark: | 0 | 9 | 23 / 15 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTimingTests.cs#L19' title='void CheckCentralPinsTimingTests.Check_LargeText_ReadsItInLinearTime()'>19</a> | 65 | 1 :heavy_check_mark: | 0 | 9 | 14 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTimingTests.cs#L16' title='void CheckCentralPinsTimingTests.Dispose()'>16</a> | 97 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTimingTests.cs#L14' title='string CheckCentralPinsTimingTests.tmp'>14</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |

<a href="#CheckCentralPinsTimingTests-class-diagram">:link: to `CheckCentralPinsTimingTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="ciscriptstepstests">
    CiScriptStepsTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `CiScriptStepsTests` contains 6 members.
- 103 total lines of source code.
- Approximately 67 lines of executable code.
- The highest cyclomatic complexity is 7 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CiScriptStepsTests.cs#L81' title='void CiScriptStepsTests.CiWorkflow_TestEnvSecret_IsOnlyOnTheLoadStep()'>81</a> | 69 | 1 :heavy_check_mark: | 0 | 7 | 9 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CiScriptStepsTests.cs#L96' title='void CiScriptStepsTests.CiWorkflow_TestEnvSteps_RunOnlyWhenTheMatrixEntryUsesTestEnv(string name)'>96</a> | 60 | 2 :heavy_check_mark: | 0 | 11 | 19 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CiScriptStepsTests.cs#L16' title='List<(string Job, HashSet<string> Env, List<(string Run, HashSet<string> Env, bool SetupDotnet)> Steps)> CiScriptStepsTests.Jobs(string workflow = "ci.yml")'>16</a> | 56 | 7 :heavy_check_mark: | 0 | 13 | 18 / 14 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CiScriptStepsTests.cs#L13' title='Regex CiScriptStepsTests.RunsScript()'>13</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CiScriptStepsTests.cs#L41' title='void CiScriptStepsTests.Workflow_EachScriptItRuns_IsBuiltFirstInAStepWithoutTestEnv(string workflow, int expected)'>41</a> | 54 | 7 :heavy_check_mark: | 0 | 9 | 28 / 18 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CiScriptStepsTests.cs#L73' title='void CiScriptStepsTests.Workflow_PortedScript_RunsTheCsNotThePy(string workflow, string script)'>73</a> | 59 | 1 :heavy_check_mark: | 0 | 6 | 16 / 15 |

<a href="#CiScriptStepsTests-class-diagram">:link: to `CiScriptStepsTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="codemetricstests">
    CodeMetricsTests :exploding_head:
  </strong>
</summary>
<br>

- The `CodeMetricsTests` contains 29 members.
- 428 total lines of source code.
- Approximately 185 lines of executable code.
- The highest cyclomatic complexity is 28 :exploding_head:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L17' title='string CodeMetricsTests.ActionPrefix'>17</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L368' title='string CodeMetricsTests.Bash(string folder, string script, Dictionary<string, string> env, string name)'>368</a> | 49 | 7 :heavy_check_mark: | 0 | 7 | 51 / 25 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L100' title='void CodeMetricsTests.Bash_GivesAStepOnlyTheWalksEnvironment()'>100</a> | 54 | 3 :heavy_check_mark: | 0 | 6 | 32 / 18 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L23' title='void CodeMetricsTests.Build_MeasuresOnlyTheSolutionsProjects()'>23</a> | 93 | 1 :heavy_check_mark: | 0 | 5 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L430' title='YamlSequenceNode CodeMetricsTests.BuildSteps(YamlMappingNode root)'>430</a> | 94 | 1 :heavy_check_mark: | 0 | 5 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L18' title='string CodeMetricsTests.CheckoutPrefix'>18</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L432' title='YamlNode? CodeMetricsTests.Child(YamlNode? node, string key)'>432</a> | 90 | 3 :heavy_check_mark: | 0 | 6 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L354' title='HashSet<string> CodeMetricsTests.Entries(string folder)'>354</a> | 98 | 1 :heavy_check_mark: | 0 | 4 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L129' title='bool CodeMetricsTests.FromParity(string path)'>129</a> | 98 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L428' title='YamlMappingNode CodeMetricsTests.Job(YamlMappingNode root)'>428</a> | 93 | 1 :heavy_check_mark: | 0 | 4 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L416' title='string CodeMetricsTests.Literal(string value)'>416</a> | 91 | 2 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L244' title='YamlMappingNode CodeMetricsTests.Map(params (string Key, YamlNode Value)[] pairs)'>244</a> | 80 | 2 :heavy_check_mark: | 0 | 5 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L289' title='SortedSet<string> CodeMetricsTests.Measured(YamlMappingNode root, IEnumerable<string> projects)'>289</a> | 39 | 22 :exploding_head: | 0 | 10 | 79 / 47 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L88' title='void CodeMetricsTests.Measured_AnEditItCantModel_Fails(string mutant, string named)'>88</a> | 53 | 1 :heavy_check_mark: | 0 | 6 | 29 / 24 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L64' title='void CodeMetricsTests.Measured_AnEditThatKeepsTheFixtures_FindsThem(string mutant)'>64</a> | 75 | 1 :heavy_check_mark: | 0 | 6 | 7 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L30' title='void CodeMetricsTests.Measured_AProjectOutsideTheSolution_IsFound(string planted)'>30</a> | 71 | 1 :heavy_check_mark: | 0 | 8 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L55' title='void CodeMetricsTests.Measured_ARemovalThroughGitHubWorkspace_RemovesTheFixtures()'>55</a> | 92 | 1 :heavy_check_mark: | 0 | 5 | 5 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L40' title='void CodeMetricsTests.Measured_WithOnlyTheCheckoutBeforeTheAction_FindsTheParityFixtures()'>40</a> | 66 | 2 :heavy_check_mark: | 0 | 7 | 13 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L133' title='YamlMappingNode CodeMetricsTests.Mutated(string mutant)'>133</a> | 45 | 28 :exploding_head: | 0 | 7 | 110 / 18 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L419' title='Regex CodeMetricsTests.QuotedExpression()'>419</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L20' title='string CodeMetricsTests.RemovalLine'>20</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L19' title='string CodeMetricsTests.RemovalStep'>19</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L358' title='string[] CodeMetricsTests.RunnerFiles'>358</a> | 86 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L242' title='YamlScalarNode CodeMetricsTests.Scalar(string value)'>242</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L253' title='SortedSet<string> CodeMetricsTests.SolutionProjects()'>253</a> | 83 | 1 :heavy_check_mark: | 0 | 3 | 4 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L413' title='Regex CodeMetricsTests.Sudo()'>413</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L435' title='string CodeMetricsTests.Text(YamlNode? node, string key)'>435</a> | 90 | 3 :heavy_check_mark: | 0 | 4 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L258' title='List<string> CodeMetricsTests.TrackedProjects()'>258</a> | 62 | 2 :heavy_check_mark: | 0 | 4 | 15 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/CodeMetricsTests.cs#L421' title='YamlMappingNode CodeMetricsTests.Workflow()'>421</a> | 80 | 1 :heavy_check_mark: | 0 | 5 | 6 / 3 |

<a href="#CodeMetricsTests-class-diagram">:link: to `CodeMetricsTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="detectchangestests">
    DetectChangesTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `DetectChangesTests` contains 19 members.
- 231 total lines of source code.
- Approximately 95 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L9' title='string DetectChangesTests.ActionsBranch'>9</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L230' title='TheoryData<string[], string, string, bool> DetectChangesTests.Bumps'>230</a> | 91 | 2 :heavy_check_mark: | 0 | 2 | 5 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L168' title='void DetectChangesTests.ChangedPaths_NamesWithSpacesAndNewlines_KeepsThemWhole()'>168</a> | 68 | 1 :heavy_check_mark: | 0 | 4 | 11 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L69' title='bool DetectChangesTests.Classify(Repo repo)'>69</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L11' title='void DetectChangesTests.Git(string repo, params string[] args)'>11</a> | 66 | 2 :heavy_check_mark: | 0 | 3 | 11 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L106' title='void DetectChangesTests.IsCodeChange_CodeChange_ReturnsTrue()'>106</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L158' title='void DetectChangesTests.IsCodeChange_CodeDeleted_ReturnsTrue()'>158</a> | 75 | 1 :heavy_check_mark: | 0 | 3 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L137' title='void DetectChangesTests.IsCodeChange_CodeMovedIntoDocs_ReturnsTrue()'>137</a> | 70 | 1 :heavy_check_mark: | 0 | 4 | 10 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L148' title='void DetectChangesTests.IsCodeChange_CodeRenamedToAMdName_ReturnsTrue()'>148</a> | 75 | 1 :heavy_check_mark: | 0 | 3 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L94' title='void DetectChangesTests.IsCodeChange_DocsOnlyChange_ReturnsFalse()'>94</a> | 69 | 1 :heavy_check_mark: | 0 | 3 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L127' title='void DetectChangesTests.IsCodeChange_EmptyDiff_ReturnsTrue()'>127</a> | 75 | 1 :heavy_check_mark: | 0 | 4 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L116' title='void DetectChangesTests.IsCodeChange_MixedChange_ReturnsTrue()'>116</a> | 72 | 1 :heavy_check_mark: | 0 | 3 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L91' title='void DetectChangesTests.IsDoc_Path_ReturnsWhetherItIsDocumentation(string path, bool doc)'>91</a> | 62 | 1 :heavy_check_mark: | 0 | 4 | 13 / 12 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L195' title='void DetectChangesTests.Run_CodeChange_NamesTheFirstCodePath()'>195</a> | 67 | 1 :heavy_check_mark: | 0 | 5 | 13 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L209' title='void DetectChangesTests.Run_CodePathWithLineBreaks_CannotStartAWorkflowCommand()'>209</a> | 65 | 1 :heavy_check_mark: | 0 | 5 | 13 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L180' title='void DetectChangesTests.Run_DocsOnlyChange_WritesTheOutputAndANotice()'>180</a> | 65 | 1 :heavy_check_mark: | 0 | 5 | 14 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L223' title='void DetectChangesTests.Run_UnknownBase_Fails()'>223</a> | 78 | 1 :heavy_check_mark: | 0 | 4 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L72' title='(int Code, string Stdout) DetectChangesTests.RunMain(Repo repo, params string[] args)'>72</a> | 79 | 1 :heavy_check_mark: | 0 | 4 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L23' title='void DetectChangesTests.Write(string repo, string path, string text)'>23</a> | 81 | 1 :heavy_check_mark: | 0 | 1 | 6 / 3 |

<a href="#DetectChangesTests-class-diagram">:link: to `DetectChangesTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="discoverteststests">
    DiscoverTestsTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `DiscoverTestsTests` contains 53 members.
- 521 total lines of source code.
- Approximately 240 lines of executable code.
- The highest cyclomatic complexity is 3 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L523' title='void DiscoverTestsTests.ConditionHolds_ConditionShapes_ReadsOnlyTheShapesItKnows(string condition, string name, bool? holds)'>523</a> | 68 | 1 :heavy_check_mark: | 0 | 5 | 9 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L16' title='void DiscoverTestsTests.Dispose()'>16</a> | 97 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L11' title='string DiscoverTestsTests.ImportParent'>11</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L140' title='void DiscoverTestsTests.IsTestProject_ConditionalSetting_AppliesOnlyWhereTheConditionHolds()'>140</a> | 71 | 1 :heavy_check_mark: | 0 | 5 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L168' title='void DiscoverTestsTests.IsTestProject_ConditionOnThePropertyItself_EvaluatesIt()'>168</a> | 73 | 1 :heavy_check_mark: | 0 | 5 | 9 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L178' title='void DiscoverTestsTests.IsTestProject_ConditionThatDoesNotHold_KeepsTheEarlierValue()'>178</a> | 71 | 1 :heavy_check_mark: | 0 | 5 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L328' title='void DiscoverTestsTests.IsTestProject_ConditionWithAPropertyReference_IsStillReadLiterally()'>328</a> | 72 | 1 :heavy_check_mark: | 0 | 6 | 11 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L88' title='void DiscoverTestsTests.IsTestProject_CsprojOverridesDirectoryBuildProps_UsesTheCsprojValue()'>88</a> | 72 | 1 :heavy_check_mark: | 0 | 5 | 9 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L60' title='void DiscoverTestsTests.IsTestProject_CsprojSetsIsTestProject_ReturnsTrue()'>60</a> | 79 | 1 :heavy_check_mark: | 0 | 5 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L158' title='void DiscoverTestsTests.IsTestProject_EachConditionShape_EvaluatesIt(string condition, string expected)'>158</a> | 62 | 1 :heavy_check_mark: | 0 | 6 | 16 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L120' title='void DiscoverTestsTests.IsTestProject_NearerPropsAndParentDisagree_UsesTheNearer()'>120</a> | 69 | 1 :heavy_check_mark: | 0 | 5 | 10 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L110' title='void DiscoverTestsTests.IsTestProject_NearerPropsImportingItsParent_InheritsIt()'>110</a> | 72 | 1 :heavy_check_mark: | 0 | 5 | 9 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L68' title='void DiscoverTestsTests.IsTestProject_ProjectSettingNothing_ReturnsFalse()'>68</a> | 75 | 1 :heavy_check_mark: | 0 | 5 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L202' title='void DiscoverTestsTests.IsTestProject_ProjectWithTheMsbuildNamespace_ReadsIt()'>202</a> | 78 | 1 :heavy_check_mark: | 0 | 5 | 9 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L212' title='void DiscoverTestsTests.IsTestProject_PropertyNameInAnyCase_ReadsIt()'>212</a> | 80 | 1 :heavy_check_mark: | 0 | 5 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L131' title='void DiscoverTestsTests.IsTestProject_RootDirectoryBuildProps_CountsIt()'>131</a> | 76 | 1 :heavy_check_mark: | 0 | 5 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L77' title='void DiscoverTestsTests.IsTestProject_SetInTestsDirectoryBuildProps_ReturnsTrue()'>77</a> | 72 | 1 :heavy_check_mark: | 0 | 5 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L98' title='void DiscoverTestsTests.IsTestProject_SeveralDirectoryBuildProps_ReadsOnlyTheNearest()'>98</a> | 70 | 1 :heavy_check_mark: | 0 | 5 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L189' title='void DiscoverTestsTests.IsTestProject_UnknownCondition_CountsAsHoldingAndLogsIt()'>189</a> | 66 | 1 :heavy_check_mark: | 0 | 4 | 12 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L220' title='void DiscoverTestsTests.IsTestProject_ValueWithOtherCaseAndWhitespace_MatchesIt()'>220</a> | 80 | 1 :heavy_check_mark: | 0 | 5 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L479' title='void DiscoverTestsTests.Matrix_SpecialCharacters_EscapesWhatJsonDumpsEscapes()'>479</a> | 77 | 1 :heavy_check_mark: | 0 | 3 | 10 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L228' title='void DiscoverTestsTests.Matrix_TestProject_CarriesItsSettings()'>228</a> | 73 | 1 :heavy_check_mark: | 0 | 6 | 11 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L40' title='List<string> DiscoverTestsTests.Names(string root, TextWriter? log = null)'>40</a> | 80 | 2 :heavy_check_mark: | 0 | 9 | 2 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L25' title='string DiscoverTestsTests.Project(string root, string folder, string body = "")'>25</a> | 74 | 1 :heavy_check_mark: | 0 | 1 | 7 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L32' title='void DiscoverTestsTests.Props(string directory, string body)'>32</a> | 94 | 1 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L35' title='void DiscoverTestsTests.PropsFile(string directory, string body, string outside = "")'>35</a> | 81 | 1 :heavy_check_mark: | 0 | 1 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L344' title='void DiscoverTestsTests.Repo_TestProjectsUsingTestEnv_AreTheOnesWhoseSubjectIsTheUi()'>344</a> | 74 | 1 :heavy_check_mark: | 0 | 4 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L355' title='void DiscoverTestsTests.Repo_WorkflowsTests_DoesNotUseTestEnv()'>355</a> | 69 | 3 :heavy_check_mark: | 0 | 5 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L494' title='void DiscoverTestsTests.Resolve_PathWithoutSymlinks_ReadsItAsPathlibDoes(string path, string resolved)'>494</a> | 74 | 1 :heavy_check_mark: | 0 | 4 | 7 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L498' title='void DiscoverTestsTests.Resolve_PathWithSymlinks_FollowsEachBeforeThePartsAfterIt()'>498</a> | 70 | 1 :heavy_check_mark: | 0 | 3 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L509' title='void DiscoverTestsTests.Resolve_SymlinkLoop_StopsAtIt()'>509</a> | 84 | 1 :heavy_check_mark: | 0 | 2 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L52' title='(int Code, string Output, string Stdout) DiscoverTestsTests.Run(string root)'>52</a> | 77 | 2 :heavy_check_mark: | 0 | 3 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L384' title='void DiscoverTestsTests.Run_NoProjects_SkipsTests()'>384</a> | 72 | 1 :heavy_check_mark: | 0 | 5 | 11 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L466' title='void DiscoverTestsTests.Run_OutputAndListTogetherOrNeither_FailsWithAUsageError()'>466</a> | 67 | 1 :heavy_check_mark: | 0 | 4 | 14 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L396' title='void DiscoverTestsTests.Run_ProjectsButNoTestProject_Fails()'>396</a> | 70 | 1 :heavy_check_mark: | 0 | 4 | 13 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L368' title='void DiscoverTestsTests.Run_TestProjects_WritesTheMatrixAndHasTests()'>368</a> | 61 | 1 :heavy_check_mark: | 0 | 6 | 15 / 12 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L425' title='void DiscoverTestsTests.RunList_Messages_KeepsThemOffStdout()'>425</a> | 67 | 1 :heavy_check_mark: | 0 | 4 | 13 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L439' title='void DiscoverTestsTests.RunList_NoProjects_PrintsNothing()'>439</a> | 72 | 1 :heavy_check_mark: | 0 | 4 | 11 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L451' title='void DiscoverTestsTests.RunList_ProjectsButNoTestProject_Fails()'>451</a> | 70 | 1 :heavy_check_mark: | 0 | 4 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L410' title='void DiscoverTestsTests.RunList_TestProjects_PrintsEachPath()'>410</a> | 67 | 1 :heavy_check_mark: | 0 | 4 | 14 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L44' title='(int Code, string Stdout, string Stderr) DiscoverTestsTests.RunMain(params string[] args)'>44</a> | 79 | 1 :heavy_check_mark: | 0 | 3 | 7 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L14' title='string DiscoverTestsTests.tmp'>14</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L9' title='string DiscoverTestsTests.True'>9</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L241' title='string DiscoverTestsTests.UsesTestEnv'>241</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L285' title='void DiscoverTestsTests.UsesTestEnv_ConditionItCannotEvaluate_CountsAsNotHoldingAndWarns()'>285</a> | 58 | 2 :heavy_check_mark: | 0 | 7 | 20 / 13 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L311' title='void DiscoverTestsTests.UsesTestEnv_ConditionWithAnUnresolvedPropertyReference_CountsAsNotHoldingAndWarns(string condition)'>311</a> | 61 | 1 :heavy_check_mark: | 0 | 7 | 22 / 12 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L255' title='void DiscoverTestsTests.UsesTestEnv_CsprojOptsIn_IsTrueForItOnly()'>255</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L247' title='void DiscoverTestsTests.UsesTestEnv_ProjectSettingNothing_IsFalse()'>247</a> | 82 | 1 :heavy_check_mark: | 0 | 3 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L264' title='void DiscoverTestsTests.UsesTestEnv_SetInDirectoryBuildPropsAndOverriddenInACsproj_ResolvesAsIsTestProjectDoes()'>264</a> | 69 | 1 :heavy_check_mark: | 0 | 3 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L275' title='void DiscoverTestsTests.UsesTestEnv_ValueOtherThanTrueOrFalse_IsIgnored()'>275</a> | 83 | 1 :heavy_check_mark: | 0 | 3 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L243' title='Dictionary<string, bool> DiscoverTestsTests.UsesTestEnvByName(string root)'>243</a> | 85 | 1 :heavy_check_mark: | 0 | 6 | 2 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L38' title='string DiscoverTestsTests.When(string condition, string body)'>38</a> | 97 | 1 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DiscoverTests/DiscoverTestsTests.cs#L18' title='void DiscoverTestsTests.WriteFile(string path, string text)'>18</a> | 90 | 1 :heavy_check_mark: | 0 | 1 | 5 / 2 |

<a href="#DiscoverTestsTests-class-diagram">:link: to `DiscoverTestsTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="draftreleasetests">
    DraftReleaseTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `DraftReleaseTests` contains 25 members.
- 223 total lines of source code.
- Approximately 103 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L15' title='void DraftReleaseTests.Dispose()'>15</a> | 97 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L92' title='void DraftReleaseTests.NamedPrs_Markers_MatchThePlanner(string body)'>92</a> | 69 | 2 :heavy_check_mark: | 0 | 6 | 12 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L135' title='void DraftReleaseTests.NamedPrs_MarkersWithAnyDecimalDigits_MatchThePlanner(string body)'>135</a> | 64 | 2 :heavy_check_mark: | 0 | 6 | 17 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L144' title='void DraftReleaseTests.NamedPrs_SeveralMarkers_NamesEachInOrder()'>144</a> | 97 | 1 :heavy_check_mark: | 0 | 2 | 3 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L10' title='string DraftReleaseTests.Notes'>10</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L53' title='void DraftReleaseTests.PublishBody_CrlfDraftNamingThisPr_ReturnsItUnchanged()'>53</a> | 85 | 1 :heavy_check_mark: | 0 | 2 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L77' title='void DraftReleaseTests.PublishBody_DraftNamingAnotherPr_Throws(string body)'>77</a> | 71 | 1 :heavy_check_mark: | 0 | 3 | 7 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L61' title='void DraftReleaseTests.PublishBody_DraftNamingThisPrInsideALongerLine_AddsItsOwnLine()'>61</a> | 75 | 1 :heavy_check_mark: | 0 | 4 | 10 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L45' title='void DraftReleaseTests.PublishBody_DraftNamingThisPrOnItsOwnLine_ReturnsItUnchanged()'>45</a> | 85 | 1 :heavy_check_mark: | 0 | 2 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L30' title='void DraftReleaseTests.PublishBody_DraftWithoutAMarker_AppendsTheNotes()'>30</a> | 84 | 1 :heavy_check_mark: | 0 | 2 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L38' title='void DraftReleaseTests.PublishBody_EmptyDraft_ReturnsJustTheNotes()'>38</a> | 83 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L156' title='void DraftReleaseTests.PublishBody_NegativePr_IsAnotherPrThanItsNumber()'>156</a> | 86 | 1 :heavy_check_mark: | 0 | 2 | 3 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L80' title='void DraftReleaseTests.PublishBody_SimilarPrNumber_MatchesOnlyTheExactNumber()'>80</a> | 77 | 1 :heavy_check_mark: | 0 | 2 | 7 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L151' title='void DraftReleaseTests.PublishBody_ThisPrsNumberOnItsOwnLine_IsItsMarker(string body, int pr)'>151</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 7 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L101' title='void DraftReleaseTests.Run_DraftAndNotes_PrintsTheBody()'>101</a> | 69 | 1 :heavy_check_mark: | 0 | 4 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L113' title='void DraftReleaseTests.Run_DraftNamingAnotherPr_FailsWithTheErrorOnStderr()'>113</a> | 67 | 1 :heavy_check_mark: | 0 | 4 | 12 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L194' title='void DraftReleaseTests.Run_DraftWithoutATag_NamesIt()'>194</a> | 70 | 1 :heavy_check_mark: | 0 | 4 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L219' title='void DraftReleaseTests.Run_Help_PrintsTheUsage()'>219</a> | 74 | 1 :heavy_check_mark: | 0 | 4 | 9 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L181' title='void DraftReleaseTests.Run_MissingNotesFile_FailsBeforeReadingStdin()'>181</a> | 71 | 1 :heavy_check_mark: | 0 | 3 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L160' title='void DraftReleaseTests.Run_NotesFile_ReadsItAsUtf8TranslatingLineEndingsAndKeepingTheBom()'>160</a> | 67 | 1 :heavy_check_mark: | 0 | 4 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L172' title='void DraftReleaseTests.Run_NotesThatAreNotUtf8_Fails()'>172</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L209' title='void DraftReleaseTests.Run_PrThatIsNotAnInt_FailsWithAUsageError(string pr, string error)'>209</a> | 66 | 1 :heavy_check_mark: | 0 | 5 | 12 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L22' title='(int Code, string Out, string Err) DraftReleaseTests.RunMain(string[] args, string stdin)'>22</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 7 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L19' title='BigInteger? DraftReleaseTests.SourcePrOf(string body)'>19</a> | 97 | 1 :heavy_check_mark: | 0 | 4 | 3 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DraftRelease/DraftReleaseTests.cs#L13' title='string DraftReleaseTests.tmp'>13</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |

<a href="#DraftReleaseTests-class-diagram">:link: to `DraftReleaseTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="environmentsecretstests">
    EnvironmentSecretsTests :warning:
  </strong>
</summary>
<br>

- The `EnvironmentSecretsTests` contains 30 members.
- 215 total lines of source code.
- Approximately 98 lines of executable code.
- The highest cyclomatic complexity is 9 :warning:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L123' title='YamlNode? EnvironmentSecretsTests.Child(YamlNode? node, string key)'>123</a> | 90 | 3 :heavy_check_mark: | 0 | 6 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L95' title='Regex EnvironmentSecretsTests.Code()'>95</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L68' title='List<string> EnvironmentSecretsTests.DocFailures(string doc)'>68</a> | 56 | 4 :heavy_check_mark: | 0 | 6 | 15 / 16 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L58' title='void EnvironmentSecretsTests.DocFailures_ExceptionParagraphMissingAnException_Fails(string stated, string replacement)'>58</a> | 68 | 1 :heavy_check_mark: | 0 | 5 | 13 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L148' title='string? EnvironmentSecretsTests.EnvironmentOf(YamlMappingNode job)'>148</a> | 88 | 4 :heavy_check_mark: | 0 | 5 | 8 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L15' title='Dictionary<string, HashSet<string>> EnvironmentSecretsTests.Environments'>15</a> | 82 | 0 :heavy_check_mark: | 0 | 3 | 8 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L184' title='void EnvironmentSecretsTests.EveryEnvironment_IsNamedStatically_AndIsOneOriginHas()'>184</a> | 67 | 6 :heavy_check_mark: | 0 | 10 | 18 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L205' title='void EnvironmentSecretsTests.EverySecret_IsReadAsSecretsDotName()'>205</a> | 89 | 1 :heavy_check_mark: | 0 | 4 | 4 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L157' title='void EnvironmentSecretsTests.EverySecretAJobNames_IsHeldByTheJobsEnvironment()'>157</a> | 89 | 1 :heavy_check_mark: | 0 | 4 | 2 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L33' title='TheoryData<string, string, string> EnvironmentSecretsTests.Excepted'>33</a> | 100 | 2 :heavy_check_mark: | 0 | 4 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L41' title='void EnvironmentSecretsTests.Exception_IsReadByItsJob_AndHeldByNoEnvironment(string workflow, string job, string secret)'>41</a> | 71 | 1 :heavy_check_mark: | 0 | 10 | 10 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L84' title='string EnvironmentSecretsTests.ExceptionParagraph(string doc)'>84</a> | 68 | 4 :heavy_check_mark: | 0 | 3 | 10 / 6 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L27' title='(string Workflow, string Job, string Secret)[] EnvironmentSecretsTests.Exceptions'>27</a> | 85 | 0 :heavy_check_mark: | 0 | 2 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L102' title='Regex EnvironmentSecretsTests.Expression()'>102</a> | 93 | 1 :heavy_check_mark: | 0 | 3 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L160' title='IEnumerable<string> EnvironmentSecretsTests.HeldFailures(string workflow, YamlMappingNode root)'>160</a> | 58 | 9 :warning: | 0 | 10 | 23 / 12 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L35' title='bool EnvironmentSecretsTests.IsException(string workflow, string job, string secret)'>35</a> | 92 | 1 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L219' title='push EnvironmentSecretsTests.jobs'>219</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L135' title='IEnumerable<(string Id, YamlMappingNode Body)> EnvironmentSecretsTests.Jobs(string workflow)'>135</a> | 94 | 1 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L137' title='IEnumerable<(string Id, YamlMappingNode Body)> EnvironmentSecretsTests.Jobs(YamlMappingNode root)'>137</a> | 84 | 2 :heavy_check_mark: | 0 | 7 | 4 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L106' title='Regex EnvironmentSecretsTests.OtherSecretsRead()'>106</a> | 93 | 1 :heavy_check_mark: | 0 | 3 | 3 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L116' title='YamlMappingNode EnvironmentSecretsTests.Parse(string text)'>116</a> | 82 | 1 :heavy_check_mark: | 0 | 4 | 6 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L217' title='string EnvironmentSecretsTests.Planted(string environment, string expression)'>217</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 3 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L208' title='IEnumerable<string> EnvironmentSecretsTests.ReadFailures(string workflow, YamlMappingNode root)'>208</a> | 66 | 1 :heavy_check_mark: | 0 | 7 | 7 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L114' title='YamlMappingNode EnvironmentSecretsTests.Root(string workflow)'>114</a> | 94 | 1 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L127' title='IEnumerable<string> EnvironmentSecretsTests.Scalars(YamlNode? node)'>127</a> | 84 | 2 :heavy_check_mark: | 0 | 7 | 8 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L99' title='Regex EnvironmentSecretsTests.SecretReference()'>99</a> | 93 | 1 :heavy_check_mark: | 0 | 3 | 3 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L143' title='SortedSet<string> EnvironmentSecretsTests.Secrets(YamlNode? node)'>143</a> | 76 | 1 :heavy_check_mark: | 0 | 6 | 4 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L51' title='void EnvironmentSecretsTests.SecretsDoc_TableAndExceptions_MatchTheTests()'>51</a> | 94 | 1 :heavy_check_mark: | 0 | 4 | 3 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L108' title='IEnumerable<string> EnvironmentSecretsTests.Workflows'>108</a> | 92 | 2 :heavy_check_mark: | 0 | 2 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/EnvironmentSecretsTests.cs#L111' title='IEnumerable<string> EnvironmentSecretsTests.WorkflowsIn(string folder)'>111</a> | 94 | 1 :heavy_check_mark: | 0 | 2 | 3 / 1 |

<a href="#EnvironmentSecretsTests-class-diagram">:link: to `EnvironmentSecretsTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="backfillblogpoststests-fakegithub">
    BackfillBlogPostsTests.FakeGitHub :heavy_check_mark:
  </strong>
</summary>
<br>

- The `BackfillBlogPostsTests.FakeGitHub` contains 9 members.
- 49 total lines of source code.
- Approximately 10 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L54' title='FakeGitHub.FakeGitHub()'>54</a> | 90 | 2 :heavy_check_mark: | 0 | 5 | 5 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L68' title='List<JsonNode?> FakeGitHub.Commits(long number)'>68</a> | 90 | 1 :heavy_check_mark: | 0 | 5 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L71' title='List<JsonNode?> FakeGitHub.Files(long number)'>71</a> | 89 | 1 :heavy_check_mark: | 0 | 5 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L60' title='JsonNode? FakeGitHub.Pull(long number)'>60</a> | 86 | 1 :heavy_check_mark: | 0 | 6 | 5 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L52' title='List<long> FakeGitHub.Pulled'>52</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L30' title='Dictionary<long, JsonObject> FakeGitHub.Pulls'>30</a> | 77 | 0 :heavy_check_mark: | 0 | 3 | 12 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L66' title='string FakeGitHub.PullTitle(BigInteger number)'>66</a> | 93 | 1 :heavy_check_mark: | 0 | 4 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L74' title='List<JsonNode?> FakeGitHub.Releases()'>74</a> | 90 | 1 :heavy_check_mark: | 0 | 7 | 1 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/BackfillBlogPosts/BackfillBlogPostsTests.cs#L44' title='List<JsonObject> FakeGitHub.ReleasesData'>44</a> | 80 | 0 :heavy_check_mark: | 0 | 4 | 6 / 1 |

<a href="#BackfillBlogPostsTests.FakeGitHub-class-diagram">:link: to `BackfillBlogPostsTests.FakeGitHub` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="fakegithub">
    FakeGitHub :question:
  </strong>
</summary>
<br>

- The `FakeGitHub` contains 0 members.
- 3 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#FakeGitHub-class-diagram">:link: to `FakeGitHub` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="releaseposttests-fakegithub">
    ReleasePostTests.FakeGitHub :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ReleasePostTests.FakeGitHub` contains 3 members.
- 24 total lines of source code.
- Approximately 3 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.cs#L41' title='FakeGitHub.FakeGitHub(List<JsonNode?>? releases = null)'>41</a> | 81 | 2 :heavy_check_mark: | 0 | 4 | 3 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.cs#L26' title='Dictionary<long, JsonObject> FakeGitHub.Pulls'>26</a> | 79 | 0 :heavy_check_mark: | 0 | 3 | 11 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.cs#L39' title='List<JsonNode?> FakeGitHub.ReleasesData'>39</a> | 100 | 0 :heavy_check_mark: | 0 | 3 | 1 / 0 |

<a href="#ReleasePostTests.FakeGitHub-class-diagram">:link: to `ReleasePostTests.FakeGitHub` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="ghtests">
    GhTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `GhTests` contains 44 members.
- 414 total lines of source code.
- Approximately 112 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L16' title='import GhTests.argparse'>16</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L112' title='import GhTests.argparse'>112</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L175' title='import GhTests.argparse'>175</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L46' title='(int Code, string Parsed) GhTests.Argparse(string[] args)'>46</a> | 76 | 3 :heavy_check_mark: | 0 | 5 | 6 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L15' title='string GhTests.ArgparseDetectChanges'>15</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L152' title='(int Code, string Parsed) GhTests.ArgparseDiscover(string[] args)'>152</a> | 76 | 3 :heavy_check_mark: | 0 | 5 | 6 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L111' title='string GhTests.ArgparseDiscoverTests'>111</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L216' title='(int Code, string Parsed) GhTests.ArgparseDraft(string[] args)'>216</a> | 81 | 2 :heavy_check_mark: | 0 | 5 | 6 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L174' title='string GhTests.ArgparseDraftRelease'>174</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L344' title='TheoryData<string> GhTests.Bytes'>344</a> | 88 | 2 :heavy_check_mark: | 0 | 2 | 19 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L63' title='TheoryData<string[]> GhTests.DetectChangesArguments'>63</a> | 79 | 2 :heavy_check_mark: | 0 | 2 | 31 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L125' title='TheoryData<string[]> GhTests.DiscoverTestsArguments'>125</a> | 82 | 2 :heavy_check_mark: | 0 | 2 | 25 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L187' title='TheoryData<string[]> GhTests.DraftReleaseArguments'>187</a> | 80 | 2 :heavy_check_mark: | 0 | 2 | 27 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L239' title='TheoryData<string> GhTests.IntTexts'>239</a> | 85 | 2 :heavy_check_mark: | 0 | 2 | 32 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L16' title='import GhTests.json'>16</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L112' title='import GhTests.json'>112</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L175' title='import GhTests.json'>175</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L52' title='(int Code, string Parsed) GhTests.Parse(string[] args)'>52</a> | 69 | 3 :heavy_check_mark: | 0 | 6 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L97' title='void GhTests.Parse_DetectChangesOptions_MatchesArgparse(string[] args)'>97</a> | 84 | 1 :heavy_check_mark: | 0 | 5 | 3 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L236' title='void GhTests.Parse_IntOption_MatchesArgparse(string[] args)'>236</a> | 84 | 1 :heavy_check_mark: | 0 | 5 | 3 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L171' title='void GhTests.Parse_RequiredMutuallyExclusiveGroup_MatchesArgparse(string[] args)'>171</a> | 84 | 1 :heavy_check_mark: | 0 | 5 | 3 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L100' title='void GhTests.Parse_UsageError_NamesTheProgramAndExitsTwo()'>100</a> | 79 | 1 :heavy_check_mark: | 0 | 4 | 9 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L158' title='(int Code, string Parsed) GhTests.ParseDiscover(string[] args)'>158</a> | 68 | 4 :heavy_check_mark: | 0 | 6 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L222' title='(int Code, string Parsed) GhTests.ParseDraft(string[] args)'>222</a> | 69 | 2 :heavy_check_mark: | 0 | 6 | 11 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L42' title='Arguments GhTests.Parser()'>42</a> | 89 | 1 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L27' title='(code, ) GhTests.print(dumps , ([,,,,,], separators)  = null)'>27</a> | 76 | 1 :heavy_check_mark: | 0 | 8 | 3 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L122' title='(code, ) GhTests.print(dumps , ([,,], separators)  = null)'>122</a> | 76 | 1 :heavy_check_mark: | 0 | 8 | 3 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L184' title='(code, ) GhTests.print(dumps , ([,,], separators)  = null)'>184</a> | 76 | 1 :heavy_check_mark: | 0 | 9 | 3 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L273' title='void GhTests.PyInt_Text_ReadsItAsPythonDoes(string text)'>273</a> | 75 | 3 :heavy_check_mark: | 0 | 8 | 10 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L302' title='void GhTests.PyRepr_Text_QuotesItAsPythonDoes(string text)'>302</a> | 68 | 1 :heavy_check_mark: | 0 | 6 | 12 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L331' title='void GhTests.PyStripAndSplitLines_Text_MatchesPython(string text)'>331</a> | 69 | 1 :heavy_check_mark: | 0 | 7 | 12 / 7 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L315' title='TheoryData<string> GhTests.PyTexts'>315</a> | 89 | 2 :heavy_check_mark: | 0 | 2 | 15 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L30' title='(int Code, string Stdout, string Stderr) GhTests.Python(string program, params string[] args)'>30</a> | 67 | 2 :heavy_check_mark: | 0 | 4 | 11 / 7 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L284' title='TheoryData<string> GhTests.ReprTexts'>284</a> | 88 | 2 :heavy_check_mark: | 0 | 2 | 17 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L414' title='void GhTests.ScriptRun_Exception_ExitsOneWithAMessage()'>414</a> | 76 | 1 :heavy_check_mark: | 0 | 5 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L392' title='void GhTests.ScriptWhich_RelativePathFolder_SkipsIt(string folder)'>392</a> | 61 | 3 :heavy_check_mark: | 0 | 3 | 24 / 13 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L377' title='void GhTests.ScriptWrite_EscapedByte_SendsItAsItself()'>377</a> | 72 | 1 :heavy_check_mark: | 0 | 5 | 11 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L364' title='void GhTests.SurrogateEscapeDecode_Bytes_MatchesPythonsSurrogateescape(string hex)'>364</a> | 68 | 1 :heavy_check_mark: | 0 | 6 | 13 / 7 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L16' title='import GhTests.sys'>16</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L112' title='import GhTests.sys'>112</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L175' title='import GhTests.sys'>175</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L25' title='except GhTests.SystemExit'>25</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L120' title='except GhTests.SystemExit'>120</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Gh/GhTests.cs#L182' title='except GhTests.SystemExit'>182</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |

<a href="#GhTests-class-diagram">:link: to `GhTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="backfillblogpoststests-lagginggithub">
    BackfillBlogPostsTests.LaggingGitHub :question:
  </strong>
</summary>
<br>

- The `BackfillBlogPostsTests.LaggingGitHub` contains 0 members.
- 2 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#BackfillBlogPostsTests.LaggingGitHub-class-diagram">:link: to `BackfillBlogPostsTests.LaggingGitHub` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="loadtestenvtests">
    LoadTestEnvTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `LoadTestEnvTests` contains 17 members.
- 164 total lines of source code.
- Approximately 80 lines of executable code.
- The highest cyclomatic complexity is 3 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L10' title='void LoadTestEnvTests.Dispose()'>10</a> | 97 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L84' title='void LoadTestEnvTests.EscapeData_SpecialCharacters_EncodesWhatTheRunnerDecodes()'>84</a> | 94 | 1 :heavy_check_mark: | 0 | 3 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L31' title='void LoadTestEnvTests.Parse_CrlfText_ReadsIt()'>31</a> | 92 | 1 :heavy_check_mark: | 0 | 3 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L39' title='void LoadTestEnvTests.Parse_LineThatIsNotNameValue_Throws(string line)'>39</a> | 69 | 1 :heavy_check_mark: | 0 | 6 | 12 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L57' title='void LoadTestEnvTests.Parse_LowercaseNameThatOnlyLooksReserved_AcceptsIt()'>57</a> | 92 | 1 :heavy_check_mark: | 0 | 3 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L23' title='void LoadTestEnvTests.Parse_NameValueLines_ReadsThemAndSkipsBlanksAndComments()'>23</a> | 79 | 1 :heavy_check_mark: | 0 | 5 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L64' title='void LoadTestEnvTests.Parse_NodeOptions_Throws(string name)'>64</a> | 75 | 1 :heavy_check_mark: | 0 | 6 | 9 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L49' title='void LoadTestEnvTests.Parse_ReservedName_Throws(string name)'>49</a> | 75 | 1 :heavy_check_mark: | 0 | 6 | 9 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L14' title='(int Code, string Output, string Log) LoadTestEnvTests.Run(string? testEnv = null)'>14</a> | 65 | 3 :heavy_check_mark: | 0 | 4 | 9 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L98' title='void LoadTestEnvTests.Run_EmptyValue_DoesNotMaskIt()'>98</a> | 76 | 1 :heavy_check_mark: | 0 | 4 | 10 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L122' title='void LoadTestEnvTests.Run_MalformedSecret_FailsWithoutPrintingValues()'>122</a> | 71 | 1 :heavy_check_mark: | 0 | 4 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L136' title='void LoadTestEnvTests.Run_NoEnvironmentGiven_ReadsTestEnvFromTheProcess()'>136</a> | 67 | 1 :heavy_check_mark: | 0 | 3 | 20 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L155' title='void LoadTestEnvTests.Run_NoOutput_FailsBeforeReadingTheSecret()'>155</a> | 65 | 1 :heavy_check_mark: | 0 | 3 | 12 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L112' title='void LoadTestEnvTests.Run_NoSecret_ExportsNothing(string? testEnv)'>112</a> | 69 | 1 :heavy_check_mark: | 0 | 6 | 12 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L72' title='void LoadTestEnvTests.Run_Secret_MasksEachValueBeforeExportingIt()'>72</a> | 71 | 1 :heavy_check_mark: | 0 | 4 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L87' title='void LoadTestEnvTests.Run_ValueWithSpecialCharacters_EscapesItBeforeMaskingIt()'>87</a> | 76 | 1 :heavy_check_mark: | 0 | 4 | 10 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/LoadTestEnv/LoadTestEnvTests.cs#L8' title='string LoadTestEnvTests.tmp'>8</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |

<a href="#LoadTestEnvTests-class-diagram">:link: to `LoadTestEnvTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="releaseposttests-nodecommand">
    ReleasePostTests.NodeCommand :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ReleasePostTests.NodeCommand` contains 4 members.
- 15 total lines of source code.
- Approximately 4 lines of executable code.
- The highest cyclomatic complexity is 3 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L467' title='NodeCommand.NodeCommand(string FileName, string? Script)'>467</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 15 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L467' title='string NodeCommand.FileName'>467</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L467' title='string? NodeCommand.Script'>467</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L469' title='ProcessStartInfo NodeCommand.Start(params string[] arguments)'>469</a> | 75 | 3 :heavy_check_mark: | 0 | 3 | 9 / 4 |

<a href="#ReleasePostTests.NodeCommand-class-diagram">:link: to `ReleasePostTests.NodeCommand` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="releasequeuetests-pagedgithub">
    ReleaseQueueTests.PagedGitHub :question:
  </strong>
</summary>
<br>

- The `ReleaseQueueTests.PagedGitHub` contains 0 members.
- 4 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#ReleaseQueueTests.PagedGitHub-class-diagram">:link: to `ReleaseQueueTests.PagedGitHub` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="pushcredentialtests">
    PushCredentialTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `PushCredentialTests` contains 15 members.
- 115 total lines of source code.
- Approximately 73 lines of executable code.
- The highest cyclomatic complexity is 6 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/PushCredentialTests.cs#L49' title='void PushCredentialTests.Checkout_PersistsNoCredential_AndTakesNoPat(string workflow, string job, string push)'>49</a> | 68 | 1 :heavy_check_mark: | 0 | 9 | 10 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/PushCredentialTests.cs#L29' title='YamlNode? PushCredentialTests.Child(YamlNode node, string key)'>29</a> | 90 | 3 :heavy_check_mark: | 0 | 6 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/PushCredentialTests.cs#L83' title='Regex PushCredentialTests.GitToOrigin()'>83</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 3 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/PushCredentialTests.cs#L85' title='bool PushCredentialTests.GivesTheHeader(string line)'>85</a> | 91 | 3 :heavy_check_mark: | 0 | 1 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/PushCredentialTests.cs#L43' title='YamlMappingNode PushCredentialTests.Job(string workflow, string job)'>43</a> | 92 | 1 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/PushCredentialTests.cs#L15' title='TheoryData<string, string, string> PushCredentialTests.Jobs'>15</a> | 90 | 2 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/PushCredentialTests.cs#L60' title='void PushCredentialTests.OnlyThePushStep_NamesThePat(string workflow, string job, string push)'>60</a> | 61 | 1 :heavy_check_mark: | 0 | 9 | 11 / 12 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/PushCredentialTests.cs#L13' title='string PushCredentialTests.Pat'>13</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/PushCredentialTests.cs#L91' title='void PushCredentialTests.PushStep_GivesTheTokenToEachGitCallToOrigin_NeverToGitConfig(string workflow, string job, string push)'>91</a> | 51 | 6 :heavy_check_mark: | 0 | 8 | 20 / 24 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/PushCredentialTests.cs#L22' title='YamlMappingNode PushCredentialTests.Root(string workflow)'>22</a> | 80 | 1 :heavy_check_mark: | 0 | 5 | 6 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/PushCredentialTests.cs#L35' title='IEnumerable<string> PushCredentialTests.Scalars(YamlNode? node)'>35</a> | 84 | 2 :heavy_check_mark: | 0 | 7 | 8 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/PushCredentialTests.cs#L45' title='List<YamlMappingNode> PushCredentialTests.Steps(string workflow, string job)'>45</a> | 92 | 1 :heavy_check_mark: | 0 | 8 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/PushCredentialTests.cs#L72' title='void PushCredentialTests.StepsBeforeThePush_SeeNoPat(string workflow, string job, string push)'>72</a> | 66 | 1 :heavy_check_mark: | 0 | 7 | 10 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/PushCredentialTests.cs#L32' title='string PushCredentialTests.Text(YamlNode node, string key)'>32</a> | 90 | 3 :heavy_check_mark: | 0 | 4 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Ci/PushCredentialTests.cs#L112' title='void PushCredentialTests.Workflow_IgnoresArtipackedOnlyForAReadOnlyCredential(string workflow, string job, string push)'>112</a> | 68 | 1 :heavy_check_mark: | 0 | 6 | 11 / 7 |

<a href="#PushCredentialTests-class-diagram">:link: to `PushCredentialTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="releaseposttests">
    ReleasePostTests :x:
  </strong>
</summary>
<br>

- The `ReleasePostTests` contains 276 members.
- 3,450 total lines of source code.
- Approximately 1,630 lines of executable code.
- The highest cyclomatic complexity is 12 :x:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L14' title='string ReleasePostTests.Adr'>14</a> | 89 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L261' title='Exception ReleasePostTests.ApiError(string error)'>261</a> | 88 | 1 :heavy_check_mark: | 0 | 8 | 13 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L92' title='void ReleasePostTests.AssertOneH1AndNoSkippedLevels(string post)'>92</a> | 70 | 1 :heavy_check_mark: | 0 | 2 | 7 / 6 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L32' title='Regex ReleasePostTests.AtxHeading'>32</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L533' title='string? ReleasePostTests.BinScript(string package, string name)'>533</a> | 65 | 6 :heavy_check_mark: | 0 | 5 | 19 / 7 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L136' title='string ReleasePostTests.BrokenLinksBody'>136</a> | 83 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L398' title='void ReleasePostTests.BuildDiff_DiffPastTheLimit_TruncatesItWithANote()'>398</a> | 70 | 1 :heavy_check_mark: | 0 | 6 | 9 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L390' title='void ReleasePostTests.BuildDiff_ExcludedFiles_SkipsThem()'>390</a> | 80 | 1 :heavy_check_mark: | 0 | 6 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L91' title='string ReleasePostTests.CardPost(string summary = "Release notes seed for v0.0.3 from PR #42.", string body = "")'>91</a> | 78 | 1 :heavy_check_mark: | 0 | 0 | 4 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Port.cs#L61' title='void ReleasePostTests.CaseInsensitiveMatching_NonAsciiLetters_MatchesWhatPythonMatches()'>61</a> | 78 | 1 :heavy_check_mark: | 0 | 2 | 9 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L223' title='TheoryData<int> ReleasePostTests.CodeFindingShapeIndexes'>223</a> | 90 | 0 :heavy_check_mark: | 0 | 4 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L204' title='Func<int, string>[] ReleasePostTests.CodeFindingShapes'>204</a> | 57 | 0 :heavy_check_mark: | 0 | 1 | 17 / 15 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L290' title='void ReleasePostTests.CodeLines_TrailingCr_TreatsItAsPartOfTheLineEnding()'>290</a> | 94 | 1 :heavy_check_mark: | 0 | 3 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Command.cs#L7' title='(int Code, string Out, string Err, string? Repository) ReleasePostTests.Command(string[] argv, Dictionary<string, string>? environment = null)'>7</a> | 64 | 2 :heavy_check_mark: | 0 | 8 | 13 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Command.cs#L64' title='void ReleasePostTests.Command_ApiKeyUnsetOrBlank_WritesNoSummary(string? key)'>64</a> | 65 | 2 :heavy_check_mark: | 0 | 7 | 14 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Command.cs#L26' title='void ReleasePostTests.Command_RepositorySources_PrefersRepoThenRepositoryThenGithubRepository(string[] argv, string variables, string expected)'>26</a> | 62 | 1 :heavy_check_mark: | 0 | 6 | 13 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Command.cs#L52' title='void ReleasePostTests.Command_TagAndPr_StripsTheTagAndReadsThePrAsIntDoes()'>52</a> | 73 | 1 :heavy_check_mark: | 0 | 5 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Command.cs#L41' title='void ReleasePostTests.Command_UsageError_ExitsTwoBeforeAnyGhCall(string[] argv, string message)'>41</a> | 63 | 1 :heavy_check_mark: | 0 | 7 | 14 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.cs#L55' title='List<JsonNode?> ReleasePostTests.Commits(long number)'>55</a> | 91 | 1 :heavy_check_mark: | 0 | 4 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L520' title='void ReleasePostTests.CommitSubject_LineEndingsAndSeparators_EndsAtMarkdownsLineEndings(string message, string expected)'>520</a> | 69 | 1 :heavy_check_mark: | 0 | 4 | 9 / 7 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L31' title='Regex ReleasePostTests.Containers'>31</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L17' title='void ReleasePostTests.CopyEmailPin(string root)'>17</a> | 80 | 1 :heavy_check_mark: | 0 | 3 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Port.cs#L58' title='void ReleasePostTests.DisplayDate_EveryFromisoformatForm_ReadsIt(string text, string expected)'>58</a> | 66 | 1 :heavy_check_mark: | 0 | 3 | 10 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L150' title='void ReleasePostTests.DisplayDate_IsoAndOtherDates_FormatsOnlyIsoDates()'>150</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.cs#L17' title='void ReleasePostTests.Dispose()'>17</a> | 97 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L51' title='void ReleasePostTests.EmailPattern_NoSingleDefinition_Throws(string source)'>51</a> | 77 | 1 :heavy_check_mark: | 0 | 5 | 6 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L38' title='void ReleasePostTests.EmailPattern_TheRepoPinSource_IsPinEmailsPattern()'>38</a> | 74 | 1 :heavy_check_mark: | 0 | 5 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L528' title='IEnumerable<string> ReleasePostTests.Executables(string pathExt)'>528</a> | 98 | 1 :heavy_check_mark: | 0 | 2 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L223' title='byte[] ReleasePostTests.FakeResponse(string data)'>223</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L30' title='Regex ReleasePostTests.FenceMarker'>30</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L484' title='NodeCommand? ReleasePostTests.FindLinter(string name, string root, string? path, string? pathExt)'>484</a> | 59 | 10 :radioactive: | 0 | 4 | 22 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L287' title='void ReleasePostTests.FindLinter_BinAsAString_RunsNodeOnThatScript()'>287</a> | 77 | 1 :heavy_check_mark: | 0 | 3 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L456' title='void ReleasePostTests.FindLinter_BinThatNamesNoScriptOfIt_IsNotFound(string bin)'>456</a> | 68 | 1 :heavy_check_mark: | 0 | 4 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L419' title='void ReleasePostTests.FindLinter_ExecutableInAnEarlierPathFolderAndALaterPackage_RunsTheExecutable()'>419</a> | 70 | 1 :heavy_check_mark: | 0 | 4 | 12 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L353' title='void ReleasePostTests.FindLinter_MissingPathFolderUnderPathExt_IsSkipped()'>353</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 10 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L343' title='void ReleasePostTests.FindLinter_NodeCmdBesideNodeExe_RunsTheFirstInPathExtsOrder(string pathExt, string runs)'>343</a> | 70 | 1 :heavy_check_mark: | 0 | 5 | 12 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L433' title='void ReleasePostTests.FindLinter_OnlyACmdShimOnWindows_IsNotFound(string? pathExt)'>433</a> | 67 | 2 :heavy_check_mark: | 0 | 5 | 13 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L409' title='void ReleasePostTests.FindLinter_OnlyAnExecutableOnPath_RunsIt()'>409</a> | 77 | 1 :heavy_check_mark: | 0 | 4 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L445' title='void ReleasePostTests.FindLinter_PackageButNoNode_IsNotFound()'>445</a> | 83 | 1 :heavy_check_mark: | 0 | 3 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L316' title='void ReleasePostTests.FindLinter_PathExtInAnotherCaseThanTheFile_RunsTheNodeOnDisk(string file, string pathExt)'>316</a> | 67 | 1 :heavy_check_mark: | 0 | 4 | 14 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L398' title='void ReleasePostTests.FindLinter_RepoPackageAndAGlobalOne_PrefersTheRepos()'>398</a> | 70 | 1 :heavy_check_mark: | 0 | 3 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L277' title='void ReleasePostTests.FindLinter_RepoPackageWithACmdShim_RunsNodeOnItsBinScript()'>277</a> | 73 | 1 :heavy_check_mark: | 0 | 3 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L328' title='void ReleasePostTests.FindLinter_TwoNodesThatDifferOnlyInCase_RunsTheFirstInOrdinalOrder()'>328</a> | 70 | 1 :heavy_check_mark: | 0 | 3 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L387' title='void ReleasePostTests.FindLinter_UnixGlobalInstall_RunsNodeOnTheScriptInLibNodeModules()'>387</a> | 70 | 1 :heavy_check_mark: | 0 | 3 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L363' title='void ReleasePostTests.FindLinter_UnreadablePathFolderUnderPathExt_IsSkipped()'>363</a> | 63 | 2 :heavy_check_mark: | 0 | 3 | 23 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L296' title='void ReleasePostTests.FindLinter_WindowsGlobalInstall_RunsNodeExeOnTheScriptBesideTheCmdShim()'>296</a> | 66 | 1 :heavy_check_mark: | 0 | 3 | 13 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L424' title='void ReleasePostTests.FirstParagraph_HtmlLookingLines_SkipsOnlyRealHtmlBlocks(string summary, string expected)'>424</a> | 78 | 1 :heavy_check_mark: | 0 | 3 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L281' title='bool ReleasePostTests.GitGrepFinds(string pattern, string file, string locale)'>281</a> | 66 | 1 :heavy_check_mark: | 0 | 2 | 15 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L298' title='bool ReleasePostTests.HasCUtf8()'>298</a> | 71 | 1 :heavy_check_mark: | 0 | 2 | 16 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L44' title='List<int> ReleasePostTests.HeadingLevels(string post)'>44</a> | 51 | 12 :x: | 0 | 7 | 46 / 21 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L89' title='void ReleasePostTests.HeadingLevels_Text_CountsEveryHeadingLookingLine(string body, int[] expected)'>89</a> | 66 | 1 :heavy_check_mark: | 0 | 4 | 10 / 7 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L378' title='TheoryData<string> ReleasePostTests.Hostile'>378</a> | 83 | 0 :heavy_check_mark: | 0 | 1 | 10 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Port.cs#L12' title='void ReleasePostTests.HtmlEntities_Table_HoldsEveryNameHtmlUnescapeReads()'>12</a> | 75 | 1 :heavy_check_mark: | 0 | 4 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L387' title='void ReleasePostTests.IsExcludedFromDiff_Path_ReturnsWhetherTheDiffLeavesItOut(string path, bool excluded)'>387</a> | 62 | 1 :heavy_check_mark: | 0 | 4 | 13 / 12 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.cs#L19' title='JsonNode? ReleasePostTests.J(string json)'>19</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Port.cs#L39' title='void ReleasePostTests.LengthsAndCuts_AstralCharacters_CountCodePoints()'>39</a> | 68 | 1 :heavy_check_mark: | 0 | 4 | 10 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L18' title='string ReleasePostTests.LinkRepo()'>18</a> | 67 | 1 :heavy_check_mark: | 0 | 1 | 12 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L227' title='Task<(int Exit, string Output)> ReleasePostTests.Lint(NodeCommand linter, string post)'>227</a> | 61 | 1 :heavy_check_mark: | 0 | 6 | 16 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L198' title='Task ReleasePostTests.Lint_PostWithATrailingSpace_FailsMarkdownlint()'>198</a> | 74 | 1 :heavy_check_mark: | 0 | 7 | 12 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L177' title='string ReleasePostTests.LintBreakingBody'>177</a> | 89 | 0 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L497' title='void ReleasePostTests.ListFiles_RecordWithUnicodeLineSeparators_ReadsItWhole()'>497</a> | 69 | 2 :heavy_check_mark: | 0 | 5 | 16 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.cs#L21' title='List<JsonNode?> ReleasePostTests.Many(string json)'>21</a> | 87 | 2 :heavy_check_mark: | 0 | 6 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L335' title='List<string> ReleasePostTests.MissingAdrRecords(string text, string root)'>335</a> | 79 | 1 :heavy_check_mark: | 0 | 4 | 4 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L147' title='void ReleasePostTests.NestHeadings_AdjacentThematicBreaks_AreNotSetextText()'>147</a> | 87 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L140' title='void ReleasePostTests.NestHeadings_ClosingFenceThenAThematicBreak_KeepsTheFence()'>140</a> | 87 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L198' title='void ReleasePostTests.NestHeadings_ContainersAndComments_ReachesIntoContainersAndSkipsComments(string text, string expected)'>198</a> | 59 | 1 :heavy_check_mark: | 0 | 3 | 24 / 15 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L214' title='void ReleasePostTests.NestHeadings_DeeplyNestedContainers_DoesNotExhaustTheStack()'>214</a> | 83 | 1 :heavy_check_mark: | 0 | 2 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L294' title='void ReleasePostTests.NestHeadings_FenceLineWithAnInfoString_DoesNotCloseTheFence()'>294</a> | 87 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L126' title='void ReleasePostTests.NestHeadings_Headings_KeepsRelativeLevelsAndFencedCode()'>126</a> | 87 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L153' title='void ReleasePostTests.NestHeadings_HeadingSpacing_IsOneSpaceAndNoClosingHashes(string text, string expected)'>153</a> | 63 | 1 :heavy_check_mark: | 0 | 3 | 15 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L286' title='void ReleasePostTests.NestHeadings_LineEndingsAndBlankLines_ReadsThemAsCommonmarkDoes(string text, string expected)'>286</a> | 68 | 1 :heavy_check_mark: | 0 | 3 | 13 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L264' title='void ReleasePostTests.NestHeadings_RawHtmlBlocks_LeavesThemAlone(string text, string expected)'>264</a> | 55 | 1 :heavy_check_mark: | 0 | 3 | 34 / 21 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L154' title='void ReleasePostTests.NestHeadings_SetextHeading_TakesItsWholeParagraph()'>154</a> | 87 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L133' title='void ReleasePostTests.NestHeadings_SetextHeadings_ConvertsThemButKeepsThematicBreaks()'>133</a> | 87 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L173' title='void ReleasePostTests.NestHeadings_SetextHeadings_FollowCommonmarkParagraphs(string text, string expected)'>173</a> | 66 | 1 :heavy_check_mark: | 0 | 3 | 15 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L572' title='void ReleasePostTests.NeutralizeLinks_ControlsInAScheme_DoNotHideIt(string text, string expected)'>572</a> | 69 | 1 :heavy_check_mark: | 0 | 3 | 13 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L588' title='void ReleasePostTests.NeutralizeLinks_LineBreakInADefinitionsScheme_EndsTheScheme(string text, string expected)'>588</a> | 66 | 1 :heavy_check_mark: | 0 | 3 | 15 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L593' title='void ReleasePostTests.NewestFirst_SameDayPosts_OrdersThemByReleaseVersion()'>593</a> | 75 | 1 :heavy_check_mark: | 0 | 4 | 10 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L247' title='void ReleasePostTests.NodeCommand_Start_PassesTheScriptThenTheArguments(string fileName, string? script, string[] expected)'>247</a> | 71 | 1 :heavy_check_mark: | 0 | 6 | 11 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L507' title='string? ReleasePostTests.NodeIn(string dir, string? pathExt)'>507</a> | 65 | 4 :heavy_check_mark: | 0 | 6 | 23 / 9 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L14' title='string ReleasePostTests.OtherOutside'>14</a> | 86 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L13' title='string ReleasePostTests.Outside'>13</a> | 86 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L392' title='List<string> ReleasePostTests.OutsideCode(string post)'>392</a> | 66 | 1 :heavy_check_mark: | 0 | 6 | 10 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L16' title='List<string> ReleasePostTests.OutsideCodeLines(string post)'>16</a> | 66 | 1 :heavy_check_mark: | 0 | 5 | 10 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L266' title='string ReleasePostTests.Package(string modules, string bin = "", markdownlint , cli2 , markdownlint , cli2 , mjs )'>266</a> | 69 | 1 :heavy_check_mark: | 0 | 5 | 8 / 5 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L37' title='TheoryData<string, string> ReleasePostTests.ParagraphBoundaries'>37</a> | 80 | 0 :heavy_check_mark: | 0 | 2 | 11 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L274' title='string ReleasePostTests.PathOf(params string[] dirs)'>274</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L278' title='string ReleasePostTests.Personal'>278</a> | 86 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L25' title='string ReleasePostTests.PinEmailPattern()'>25</a> | 79 | 1 :heavy_check_mark: | 0 | 5 | 6 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L95' title='void ReleasePostTests.PostExcerpt_AiSummarySection_PrefersIt()'>95</a> | 84 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L126' title='void ReleasePostTests.PostExcerpt_CodeBlocksAndTables_SkipsThem()'>126</a> | 85 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L625' title='void ReleasePostTests.PostExcerpt_EscapedText_ReadsItAsTheTextItStandsFor()'>625</a> | 81 | 1 :heavy_check_mark: | 0 | 3 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L102' title='void ReleasePostTests.PostExcerpt_FrontMatterSummary_PrefersItOverTheDescription()'>102</a> | 85 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L268' title='void ReleasePostTests.PostExcerpt_HtmlBlock_NeverUsesItAsTheExcerpt()'>268</a> | 77 | 1 :heavy_check_mark: | 0 | 3 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L119' title='void ReleasePostTests.PostExcerpt_List_JoinsItAndKeepsSnakeCase()'>119</a> | 85 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L133' title='void ReleasePostTests.PostExcerpt_NoDescription_ReturnsEmpty()'>133</a> | 86 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L109' title='void ReleasePostTests.PostExcerpt_SeedSummaryHeadingsAndIssueReferences_SkipsThem()'>109</a> | 83 | 1 :heavy_check_mark: | 0 | 2 | 9 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L313' title='void ReleasePostTests.PostExcerpt_SummaryHeadingInsideAFencedExample_SkipsIt(string title, string level)'>313</a> | 70 | 1 :heavy_check_mark: | 0 | 3 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L352' title='void ReleasePostTests.PostsForPr_PostNames_MatchesThePrTheNameStartsWith()'>352</a> | 60 | 2 :heavy_check_mark: | 0 | 6 | 13 / 12 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L191' title='string ReleasePostTests.PostText(string root)'>191</a> | 94 | 1 :heavy_check_mark: | 0 | 1 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.cs#L48' title='JsonNode? ReleasePostTests.Pull(long number)'>48</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.cs#L50' title='string ReleasePostTests.PullTitle(BigInteger number)'>50</a> | 88 | 4 :heavy_check_mark: | 0 | 5 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L487' title='void ReleasePostTests.RebaseReadmeLinks_AbsoluteAnchorQueryAndRootRelativeLinks_KeepsThem()'>487</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L342' title='void ReleasePostTests.RebaseReadmeLinks_CloseBracketWithoutALabel_DoesNotRebaseIt(string text, string expected)'>342</a> | 82 | 1 :heavy_check_mark: | 0 | 3 | 5 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L63' title='void ReleasePostTests.RebaseReadmeLinks_CodeSpanAtAParagraphEnd_EndsIt(string id, string shape)'>63</a> | 74 | 1 :heavy_check_mark: | 0 | 4 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L528' title='void ReleasePostTests.RebaseReadmeLinks_CodeSpansAndIndentedCode_LeavesThemAlone(string text)'>528</a> | 66 | 1 :heavy_check_mark: | 0 | 3 | 15 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L415' title='void ReleasePostTests.RebaseReadmeLinks_DefinitionInsideACodeSpan_LeavesItAlone()'>415</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L295' title='void ReleasePostTests.RebaseReadmeLinks_DefinitionWithBackticksInLabelAndTitle_RebasesIt()'>295</a> | 98 | 1 :heavy_check_mark: | 0 | 2 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L494' title='void ReleasePostTests.RebaseReadmeLinks_FencedCode_LeavesItAlone()'>494</a> | 87 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L501' title='void ReleasePostTests.RebaseReadmeLinks_FencedCodeInBlockQuotes_LeavesItAlone()'>501</a> | 82 | 1 :heavy_check_mark: | 0 | 2 | 13 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L381' title='void ReleasePostTests.RebaseReadmeLinks_InlineHtmlInALabel_ReadsItWhole(string text, string expected)'>381</a> | 52 | 1 :heavy_check_mark: | 0 | 3 | 38 / 26 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L407' title='void ReleasePostTests.RebaseReadmeLinks_LinkHoldingALineEnding_RebasesIt(string text, string expected)'>407</a> | 65 | 1 :heavy_check_mark: | 0 | 3 | 16 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L189' title='void ReleasePostTests.RebaseReadmeLinks_LinkTitleWithCode_KeepsIt(string text, string expected)'>189</a> | 71 | 1 :heavy_check_mark: | 0 | 3 | 10 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L487' title='void ReleasePostTests.RebaseReadmeLinks_ReferenceDefinition_KeepsItsLabelAndTitleAsWritten(string text, string expected)'>487</a> | 77 | 1 :heavy_check_mark: | 0 | 3 | 7 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L330' title='void ReleasePostTests.RebaseReadmeLinks_ReferenceDefinitions_ReadsThemBeforeCodeSpans(string text, string expected)'>330</a> | 54 | 1 :heavy_check_mark: | 0 | 3 | 34 / 22 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L484' title='void ReleasePostTests.RebaseReadmeLinks_RelativeLinks_RebasesThem(string text, string expected)'>484</a> | 58 | 1 :heavy_check_mark: | 0 | 3 | 26 / 16 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L550' title='void ReleasePostTests.RebaseReadmeLinks_TextBesideCode_StillRebasesIt(string text, string expected)'>550</a> | 63 | 1 :heavy_check_mark: | 0 | 3 | 22 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L55' title='void ReleasePostTests.RedactEmails_AnAddressOutsideTheAllowlist_ReplacesTheWholeAddress()'>55</a> | 73 | 1 :heavy_check_mark: | 0 | 5 | 10 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L253' title='void ReleasePostTests.RedactSummary_KeptSummary_LeavesNoAddressInTheRenderedPostOrItsCard()'>253</a> | 55 | 5 :heavy_check_mark: | 0 | 8 | 28 / 13 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L358' title='void ReleasePostTests.RedactSummary_SummaryThatReadsAsAnAddressWithTheLongSAsAnS_DropsIt()'>358</a> | 77 | 1 :heavy_check_mark: | 0 | 5 | 12 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L570' title='void ReleasePostTests.RenderBlogsHtml_ManyPosts_ShowsTheNewestTenFirst()'>570</a> | 59 | 2 :heavy_check_mark: | 0 | 2 | 22 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L167' title='void ReleasePostTests.RenderBlogsHtml_NoPosts_ShowsAnEmptyMessage()'>167</a> | 97 | 1 :heavy_check_mark: | 0 | 3 | 5 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L157' title='void ReleasePostTests.RenderBlogsHtml_TitlesAndExcerpts_EscapesThem()'>157</a> | 72 | 1 :heavy_check_mark: | 0 | 4 | 9 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L341' title='void ReleasePostTests.RenderCommits_Commits_ListsSubjectsOnly()'>341</a> | 83 | 1 :heavy_check_mark: | 0 | 6 | 10 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L352' title='void ReleasePostTests.RenderCommits_NoCommits_SaysSo()'>352</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L470' title='void ReleasePostTests.RenderCommits_SubjectLookingLikeAReferenceDefinition_NeverStartsOne(string subject, string expected)'>470</a> | 51 | 1 :heavy_check_mark: | 0 | 5 | 43 / 27 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L467' title='void ReleasePostTests.RenderCommits_Subjects_EscapesThem()'>467</a> | 69 | 1 :heavy_check_mark: | 0 | 5 | 6 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L534' title='void ReleasePostTests.RenderCommits_SubjectWithALoneCr_RendersOnlyThePartBeforeIt()'>534</a> | 84 | 1 :heavy_check_mark: | 0 | 6 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L526' title='void ReleasePostTests.RenderCommits_SubjectWithAUnicodeSeparator_RendersOneListItem(string separator)'>526</a> | 76 | 1 :heavy_check_mark: | 0 | 7 | 9 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L479' title='void ReleasePostTests.RenderFiles_FileNames_RendersThemAsCodeThatCannotBreakOut(string name, string expected)'>479</a> | 67 | 1 :heavy_check_mark: | 0 | 8 | 11 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L355' title='void ReleasePostTests.RenderFiles_Files_GroupsThemByAreaInFixedOrder()'>355</a> | 79 | 1 :heavy_check_mark: | 0 | 6 | 20 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L460' title='void ReleasePostTests.RenderPost_AiSummary_EscapesIt()'>460</a> | 81 | 1 :heavy_check_mark: | 0 | 4 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L101' title='void ReleasePostTests.RenderPost_AnyPr_StartsWithOneH1AndNeverSkipsALevel()'>101</a> | 71 | 1 :heavy_check_mark: | 0 | 5 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L135' title='void ReleasePostTests.RenderPost_CodeSpansAroundCommentsAndLinks_RendersThemInert(string body)'>135</a> | 63 | 2 :heavy_check_mark: | 0 | 6 | 17 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L157' title='void ReleasePostTests.RenderPost_CodeSpanWithATab_WritesItAsCodeHtml()'>157</a> | 77 | 1 :heavy_check_mark: | 0 | 3 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L204' title='void ReleasePostTests.RenderPost_FenceInAnHtmlComment_DoesNotSwallowTheRest(string comment)'>204</a> | 66 | 1 :heavy_check_mark: | 0 | 7 | 11 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L118' title='void ReleasePostTests.RenderPost_HeadingsInTheDescriptionAndSummary_KeepsThemNested(string description)'>118</a> | 63 | 1 :heavy_check_mark: | 0 | 4 | 15 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L111' title='void ReleasePostTests.RenderPost_LinkInIndentedCode_IsLeftAsWritten()'>111</a> | 67 | 1 :heavy_check_mark: | 0 | 8 | 12 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L182' title='Task ReleasePostTests.RenderPost_LintBreakingPrText_PassesMarkdownlint()'>182</a> | 66 | 1 :heavy_check_mark: | 0 | 11 | 13 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L112' title='void ReleasePostTests.RenderPost_MultiLineCodeSpanWithATab_IsLeftAsWritten()'>112</a> | 81 | 1 :heavy_check_mark: | 0 | 3 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L127' title='void ReleasePostTests.RenderPost_MultiLineRiskyCodeSpan_IsWrittenAsMainWritesIt(string body, string expected)'>127</a> | 67 | 1 :heavy_check_mark: | 0 | 4 | 13 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L453' title='void ReleasePostTests.RenderPost_PrBody_EscapesIt()'>453</a> | 81 | 1 :heavy_check_mark: | 0 | 3 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L403' title='void ReleasePostTests.RenderPost_RawHtml_KeepsItOutOfThePostOutsideCode(string body)'>403</a> | 74 | 2 :heavy_check_mark: | 0 | 7 | 11 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L612' title='void ReleasePostTests.RenderPost_TextWithEndraw_CannotEndTheRawBlock()'>612</a> | 65 | 1 :heavy_check_mark: | 0 | 3 | 12 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L22' title='void ReleasePostTests.RenderPost_Title_IsAValidYamlDoubleQuotedScalar()'>22</a> | 82 | 1 :heavy_check_mark: | 0 | 4 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L414' title='void ReleasePostTests.RenderPostAndTables_PrTitle_EscapesItEverywhere()'>414</a> | 62 | 1 :heavy_check_mark: | 0 | 5 | 15 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L410' title='void ReleasePostTests.ReplaceBetween_Markers_KeepsThemAndTheirIndent()'>410</a> | 75 | 1 :heavy_check_mark: | 0 | 2 | 10 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L419' title='void ReleasePostTests.ReplaceBetween_NoMarkers_ReturnsNull()'>419</a> | 95 | 1 :heavy_check_mark: | 0 | 2 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.cs#L12' title='string ReleasePostTests.Repo'>12</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L132' title='void ReleasePostTests.RepoLinks_AdrPathOutsideALink_IsLeftAsWritten(string text)'>132</a> | 77 | 1 :heavy_check_mark: | 0 | 3 | 6 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L315' title='void ReleasePostTests.RepoLinks_BlogFileNamedLikeAScheme_IsLinkedAsARelativePath(string text, string expected)'>315</a> | 63 | 1 :heavy_check_mark: | 0 | 3 | 17 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L331' title='void ReleasePostTests.RepoLinks_DefinitionWithItsDestinationOnTheNextLine_IsRelinked(string text, string expected)'>331</a> | 73 | 1 :heavy_check_mark: | 0 | 3 | 8 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L296' title='void ReleasePostTests.RepoLinks_DestinationItCantReadAsAPath_IsLeftAsWritten(string text)'>296</a> | 74 | 1 :heavy_check_mark: | 0 | 3 | 9 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L304' title='void ReleasePostTests.RepoLinks_DestinationWithANul_IsLeftAsWritten(string text)'>304</a> | 77 | 1 :heavy_check_mark: | 0 | 3 | 7 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L106' title='void ReleasePostTests.RepoLinks_IndentedProse_IsRelinked(string text, string expected)'>106</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 7 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L79' title='void ReleasePostTests.RepoLinks_LinkInACodeSpanOverLines_IsLeftAsWritten(string text)'>79</a> | 74 | 1 :heavy_check_mark: | 0 | 3 | 8 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L98' title='void ReleasePostTests.RepoLinks_LinkInIndentedCode_IsLeftAsWritten(string text)'>98</a> | 77 | 1 :heavy_check_mark: | 0 | 3 | 7 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L90' title='void ReleasePostTests.RepoLinks_LinkOutsideACodeSpan_IsRelinked(string text, string expected)'>90</a> | 73 | 1 :heavy_check_mark: | 0 | 3 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L124' title='void ReleasePostTests.RepoLinks_LinkToAMissingAdr_LinksTheFileOnGitHub()'>124</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 5 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L61' title='void ReleasePostTests.RepoLinks_NameAtTheRootAndInTheBlogFolder_IsTheRootFile(string text, string expected, string expectedWithNoRepoUrl)'>61</a> | 64 | 1 :heavy_check_mark: | 0 | 3 | 16 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L70' title='void ReleasePostTests.RepoLinks_NoRepoUrl_LinksTheFileFromTheRepoRoot()'>70</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L49' title='void ReleasePostTests.RepoLinks_RepoRelativeLink_ResolvesFromTheBlogFolder(string text, string expected)'>49</a> | 56 | 1 :heavy_check_mark: | 0 | 3 | 22 / 16 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L12' title='string ReleasePostTests.RepoUrl'>12</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L212' title='NodeCommand ReleasePostTests.RequireLinter()'>212</a> | 69 | 3 :heavy_check_mark: | 0 | 3 | 17 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L226' title='void ReleasePostTests.Run_ApiAnswers_IncludesTheSummary()'>226</a> | 51 | 1 :heavy_check_mark: | 0 | 7 | 34 / 24 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L279' title='void ReleasePostTests.Run_ApiFails_WritesThePostWithoutASummary(string error)'>279</a> | 62 | 1 :heavy_check_mark: | 0 | 5 | 18 / 12 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L43' title='void ReleasePostTests.Run_BlogIndex_ListsThePostOnce()'>43</a> | 71 | 1 :heavy_check_mark: | 0 | 2 | 10 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L306' title='void ReleasePostTests.Run_DependabotPrWithAKey_WritesNoSummary()'>306</a> | 60 | 1 :heavy_check_mark: | 0 | 9 | 22 / 13 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L119' title='void ReleasePostTests.Run_DescriptionHoldsAnAddress_LeavesItForThePrDescriptionCheck()'>119</a> | 65 | 1 :heavy_check_mark: | 0 | 9 | 14 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L294' title='void ReleasePostTests.Run_EmptyApiAnswer_WritesThePostWithoutASummary()'>294</a> | 71 | 1 :heavy_check_mark: | 0 | 2 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L24' title='void ReleasePostTests.Run_IndexHtmlWithoutMarkers_LeavesItAlone()'>24</a> | 77 | 1 :heavy_check_mark: | 0 | 2 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L422' title='void ReleasePostTests.Run_MissingDocsReadme_LeavesItMissing()'>422</a> | 74 | 1 :heavy_check_mark: | 0 | 2 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L194' title='void ReleasePostTests.Run_NoApiKey_WritesThePostWithoutASummary()'>194</a> | 61 | 2 :heavy_check_mark: | 0 | 2 | 28 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L476' title='void ReleasePostTests.Run_NoPinSource_WritesThePostWithoutTheSummary()'>476</a> | 70 | 1 :heavy_check_mark: | 0 | 4 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L329' title='void ReleasePostTests.Run_PostRewrittenUnderANewName_DropsTheOldOne()'>329</a> | 58 | 1 :heavy_check_mark: | 0 | 2 | 22 / 15 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Port.cs#L105' title='void ReleasePostTests.Run_PrWithNoMergedAt_DatesItTodayInUtcEverywhere(string shape)'>105</a> | 56 | 4 :heavy_check_mark: | 0 | 11 | 26 / 15 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L433' title='void ReleasePostTests.Run_ReadmeAndIndex_WritesTheirTables()'>433</a> | 55 | 1 :heavy_check_mark: | 0 | 2 | 26 / 19 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L554' title='void ReleasePostTests.Run_ReadmeLinks_RebasesThemInDocsReadmeOnly()'>554</a> | 64 | 1 :heavy_check_mark: | 0 | 2 | 15 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L13' title='void ReleasePostTests.Run_ReadmeWithALegacyDevBlogBlock_RemovesIt()'>13</a> | 71 | 1 :heavy_check_mark: | 0 | 2 | 10 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L604' title='void ReleasePostTests.Run_ReadmeWithoutMarkers_AddsTheReleasesSectionAfterAbout()'>604</a> | 68 | 1 :heavy_check_mark: | 0 | 2 | 11 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L325' title='void ReleasePostTests.Run_SummaryHoldsACaseFoldingLetter_LeavesNoAddressPinEmailFindsInAnyLocale(string template)'>325</a> | 50 | 6 :heavy_check_mark: | 0 | 5 | 41 / 26 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L134' title='void ReleasePostTests.Run_SummaryHoldsAnAddressAsAnEntity_LeavesNoAddressInThePost()'>134</a> | 75 | 1 :heavy_check_mark: | 0 | 4 | 10 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L89' title='void ReleasePostTests.Run_SummaryHoldsAnAddressFollowedByANonAsciiLetter_RedactsIt(string letters)'>89</a> | 60 | 1 :heavy_check_mark: | 0 | 5 | 21 / 13 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L189' title='void ReleasePostTests.Run_SummaryHoldsAnAddressOnlyItsExcerptParagraphReads_LeavesNoAddressInTheIndex()'>189</a> | 67 | 1 :heavy_check_mark: | 0 | 4 | 15 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L164' title='void ReleasePostTests.Run_SummaryHoldsAnAddressOnlyItsPlainTextReads_LeavesNoAddressInThePostOrTheIndex(string template, string dot)'>164</a> | 50 | 1 :heavy_check_mark: | 0 | 7 | 41 / 27 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L66' title='void ReleasePostTests.Run_SummaryHoldsAnAddressOutsideTheAllowlist_ReplacesItAndLogsOnlyTheCount()'>66</a> | 61 | 1 :heavy_check_mark: | 0 | 4 | 17 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L209' title='void ReleasePostTests.Run_SummaryHoldsAnAllowedAddressItsShortenedExcerptCuts_LeavesNoAddressInTheIndex(string local, string domain, string kept)'>209</a> | 56 | 1 :heavy_check_mark: | 0 | 5 | 25 / 16 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L463' title='void ReleasePostTests.Run_SummaryHoldsMarkupButNoAddress_KeepsItInThePostAndTheIndex()'>463</a> | 69 | 1 :heavy_check_mark: | 0 | 3 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L106' title='void ReleasePostTests.Run_SummaryHoldsOnlyAllowedAddresses_KeepsThemAndLogsNothing()'>106</a> | 70 | 1 :heavy_check_mark: | 0 | 3 | 12 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L448' title='void ReleasePostTests.Run_SummaryWhoseRelinkedLinkHoldsAnAddress_IsDropped()'>448</a> | 65 | 1 :heavy_check_mark: | 0 | 9 | 17 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L235' title='void ReleasePostTests.Run_SummaryWhoseTabTidyLinesTurnsIntoEmphasis_LeavesNoAddressInTheIndex(string summary)'>235</a> | 63 | 1 :heavy_check_mark: | 0 | 5 | 20 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L416' title='Task ReleasePostTests.Run_SummaryWithARepoRelativeLink_IsRelinkedAndPassesTheChecks()'>416</a> | 56 | 1 :heavy_check_mark: | 0 | 6 | 30 / 15 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L33' title='void ReleasePostTests.Run_Twice_LeavesEveryFileUnchanged()'>33</a> | 77 | 1 :heavy_check_mark: | 0 | 2 | 9 / 5 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L29' title='string ReleasePostTests.S'>29</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L642' title='void ReleasePostTests.SafeUnescape_AnyText_NeverThrows(string text, string expected)'>642</a> | 86 | 1 :heavy_check_mark: | 0 | 4 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Port.cs#L30' title='void ReleasePostTests.SafeUnescape_CharacterReferences_ReadsThemAsHtmlUnescapeDoes(string text, string expected)'>30</a> | 66 | 1 :heavy_check_mark: | 0 | 3 | 11 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L284' title='void ReleasePostTests.SanitizeAndRebase_AngleBracketDestination_KeepsItWorking(string body, string expected)'>284</a> | 64 | 1 :heavy_check_mark: | 0 | 3 | 16 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L480' title='void ReleasePostTests.SanitizeAndRebase_AutolinkInALabel_DoesNotCloseIt(string text, string expected)'>480</a> | 81 | 1 :heavy_check_mark: | 0 | 3 | 5 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L76' title='void ReleasePostTests.SanitizeAndRebase_CodeSpanOverAContinuationLine_StillCrossesIt(string id, string shape)'>76</a> | 63 | 1 :heavy_check_mark: | 0 | 3 | 14 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L428' title='void ReleasePostTests.SanitizeInline_TitleLookingLikeAReferenceDefinition_KeepsItsCode()'>428</a> | 98 | 1 :heavy_check_mark: | 0 | 2 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L119' title='void ReleasePostTests.SanitizeInline_TitleWithCodeSpans_KeepsTheirCommentsAndLinks()'>119</a> | 94 | 1 :heavy_check_mark: | 0 | 2 | 6 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L594' title='void ReleasePostTests.SanitizeMarkdown_Autolinks_KeepsThemWorking()'>594</a> | 98 | 1 :heavy_check_mark: | 0 | 2 | 6 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L267' title='void ReleasePostTests.SanitizeMarkdown_BacktickLineWithBackticksAfterIt_IsACodeSpan(string body, string expected)'>267</a> | 72 | 1 :heavy_check_mark: | 0 | 3 | 10 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L238' title='void ReleasePostTests.SanitizeMarkdown_CloseBracketWithoutALabel_StartsNoLink(string body, string expected)'>238</a> | 69 | 1 :heavy_check_mark: | 0 | 3 | 14 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L486' title='void ReleasePostTests.SanitizeMarkdown_Code_KeepsItsText()'>486</a> | 84 | 1 :heavy_check_mark: | 0 | 2 | 10 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L497' title='void ReleasePostTests.SanitizeMarkdown_CodeBlock_RewritesItAsAFenceBothParsersAgreeOn()'>497</a> | 98 | 1 :heavy_check_mark: | 0 | 2 | 6 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L504' title='void ReleasePostTests.SanitizeMarkdown_CodeBlockInAList_MovesItOut()'>504</a> | 87 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L34' title='void ReleasePostTests.SanitizeMarkdown_CodeSpanAcrossLineBreaks_KeepsItACodeSpan(string body, string expected)'>34</a> | 77 | 1 :heavy_check_mark: | 0 | 3 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L52' title='void ReleasePostTests.SanitizeMarkdown_CodeSpanAtAParagraphEnd_EndsIt(string id, string shape)'>52</a> | 72 | 1 :heavy_check_mark: | 0 | 4 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L116' title='void ReleasePostTests.SanitizeMarkdown_CodeSpanHoldingAComment_FindsTheSpanFirst(string body, string expected)'>116</a> | 69 | 1 :heavy_check_mark: | 0 | 3 | 15 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L291' title='void ReleasePostTests.SanitizeMarkdown_CodeSpanInAContainer_DropsTheMarkersOfItsLaterLines(string body, string expected)'>291</a> | 77 | 1 :heavy_check_mark: | 0 | 3 | 7 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L165' title='void ReleasePostTests.SanitizeMarkdown_CodeWithBlankLines_KeepsThem(string body, string expected)'>165</a> | 77 | 1 :heavy_check_mark: | 0 | 3 | 5 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L159' title='void ReleasePostTests.SanitizeMarkdown_CodeWithTabs_KeepsThem(string body, string expected)'>159</a> | 74 | 1 :heavy_check_mark: | 0 | 3 | 8 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L388' title='void ReleasePostTests.SanitizeMarkdown_CommentAfterACloseBracketWithoutALabel_DropsIt()'>388</a> | 98 | 1 :heavy_check_mark: | 0 | 2 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L494' title='void ReleasePostTests.SanitizeMarkdown_EscapedAutolink_ScansItAsText(string body, string expected)'>494</a> | 81 | 1 :heavy_check_mark: | 0 | 3 | 5 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L511' title='void ReleasePostTests.SanitizeMarkdown_FenceLineThatWasNotAFence_EscapesIt()'>511</a> | 98 | 1 :heavy_check_mark: | 0 | 2 | 5 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L517' title='void ReleasePostTests.SanitizeMarkdown_HtmlComments_DropsThem()'>517</a> | 98 | 1 :heavy_check_mark: | 0 | 2 | 5 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L256' title='void ReleasePostTests.SanitizeMarkdown_IndentedCodeInDifferentContainers_KeepsThemApart(string body)'>256</a> | 78 | 1 :heavy_check_mark: | 0 | 3 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L384' title='void ReleasePostTests.SanitizeMarkdown_InlineHtmlInALabel_StillEscapesIt()'>384</a> | 98 | 1 :heavy_check_mark: | 0 | 2 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L606' title='void ReleasePostTests.SanitizeMarkdown_KramdownAttributeListsAndExtensions_NeutralizesThem(string text, string expected)'>606</a> | 71 | 1 :heavy_check_mark: | 0 | 3 | 10 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L96' title='void ReleasePostTests.SanitizeMarkdown_LabelWithAnEscapedFootnoteOpener_NeutralizesIt()'>96</a> | 87 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L150' title='void ReleasePostTests.SanitizeMarkdown_LinkBesideCode_StillNeutralizesIt(string body, string expected)'>150</a> | 77 | 1 :heavy_check_mark: | 0 | 3 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L412' title='void ReleasePostTests.SanitizeMarkdown_LinkHoldingALineEnding_NeutralizesIt(string body, string expected)'>412</a> | 81 | 1 :heavy_check_mark: | 0 | 3 | 4 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L176' title='void ReleasePostTests.SanitizeMarkdown_LinkTitleWithCode_KeepsIt()'>176</a> | 98 | 1 :heavy_check_mark: | 0 | 2 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Port.cs#L90' title='Task ReleasePostTests.SanitizeMarkdown_MalformedLabelOfAstralCharacters_ReadsItWithoutBacktracking(string opener)'>90</a> | 65 | 1 :heavy_check_mark: | 0 | 4 | 13 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L648' title='void ReleasePostTests.SanitizeMarkdown_OversizedCharacterReference_SanitizesItWithoutThrowing()'>648</a> | 70 | 1 :heavy_check_mark: | 0 | 3 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L247' title='void ReleasePostTests.SanitizeMarkdown_QuotedIndentedCode_KeepsItsBlankLines(string body, string expected)'>247</a> | 74 | 1 :heavy_check_mark: | 0 | 3 | 8 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L334' title='void ReleasePostTests.SanitizeMarkdown_ReferenceDefinitionWithCode_KeepsIt()'>334</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L558' title='void ReleasePostTests.SanitizeMarkdown_UnsafeLinkSchemes_NeutralizesThem(string text, string expected)'>558</a> | 86 | 1 :heavy_check_mark: | 0 | 4 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L25' title='JsonObject ReleasePostTests.SanitizerCommit(string message)'>25</a> | 91 | 1 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L12' title='string ReleasePostTests.SanitizerFormat(string shape, string a, string b)'>12</a> | 92 | 1 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L323' title='void ReleasePostTests.Section_NestedDescriptionHeadings_DoNotEndIt()'>323</a> | 90 | 1 :heavy_check_mark: | 0 | 5 | 6 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L332' title='void ReleasePostTests.Section_PostsFromBeforeAndAfterTheH1Title_ReadsBoth(string title, string level)'>332</a> | 73 | 1 :heavy_check_mark: | 0 | 3 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L301' title='void ReleasePostTests.Section_SummaryHeadingInsideThePrDescription_IgnoresIt()'>301</a> | 79 | 1 :heavy_check_mark: | 0 | 4 | 9 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L230' title='TheoryData<int> ReleasePostTests.SectionShapeIndexes'>230</a> | 90 | 0 :heavy_check_mark: | 0 | 4 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L222' title='Func<int, string>[] ReleasePostTests.Shapes'>222</a> | 70 | 0 :heavy_check_mark: | 0 | 1 | 6 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L140' title='void ReleasePostTests.Shorten_LongExcerpt_CutsItAtAWordWithAnEllipsis()'>140</a> | 74 | 1 :heavy_check_mark: | 0 | 2 | 9 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs#L14' title='void ReleasePostTests.Slugify_Title_MatchesTheWorkflowSlug()'>14</a> | 84 | 1 :heavy_check_mark: | 0 | 3 | 9 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Port.cs#L36' title='void ReleasePostTests.Slugify_TitleWithNonAsciiLetters_LowersItAsPythonDoes(string title, string expected)'>36</a> | 80 | 1 :heavy_check_mark: | 0 | 4 | 4 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Port.cs#L137' title='void ReleasePostTests.SourcePrOf_Marker_ReadsItAsPythonsDigitClassAndIntDo(string body, string? expected)'>137</a> | 67 | 2 :heavy_check_mark: | 0 | 7 | 15 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L374' title='void ReleasePostTests.SummaryAsWritten_AnyPrText_WritesTheSummaryAsRenderPostDoes()'>374</a> | 51 | 6 :heavy_check_mark: | 0 | 7 | 44 / 19 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L31' title='UrlOpen ReleasePostTests.SummaryOf(string text)'>31</a> | 85 | 1 :heavy_check_mark: | 0 | 4 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Emails.cs#L35' title='string ReleasePostTests.SummarySection(string post)'>35</a> | 94 | 1 :heavy_check_mark: | 0 | 3 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L433' title='void ReleasePostTests.Tables_LiquidInATitleAutolink_EncodesIt(string title, string encoded)'>433</a> | 57 | 3 :heavy_check_mark: | 0 | 7 | 22 / 14 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L68' title='void ReleasePostTests.Tables_Separators_UseTheCompactStyle()'>68</a> | 72 | 1 :heavy_check_mark: | 0 | 3 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L67' title='void ReleasePostTests.TidyLines_CodeSpan_IsLeftAsItRenders(string text, string expected)'>67</a> | 72 | 1 :heavy_check_mark: | 0 | 3 | 11 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L134' title='void ReleasePostTests.TidyLines_FencedCode_IsLeftAsWritten()'>134</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L37' title='void ReleasePostTests.TidyLines_HardTabs_BecomeSpacesOrAnEntity(string text, string expected)'>37</a> | 71 | 1 :heavy_check_mark: | 0 | 3 | 10 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L55' title='void ReleasePostTests.TidyLines_LineStartHash_IsEscapedUnlessAHeading(string text, string expected)'>55</a> | 62 | 1 :heavy_check_mark: | 0 | 3 | 17 / 12 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L104' title='void ReleasePostTests.TidyLines_MultiLineCodeSpan_IsLeftAsWritten(string text)'>104</a> | 52 | 1 :heavy_check_mark: | 0 | 3 | 36 / 30 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L108' title='void ReleasePostTests.TidyLines_MultiLineCodeSpan_LeavesOnlyItsOwnLinesAsWritten()'>108</a> | 98 | 1 :heavy_check_mark: | 0 | 2 | 3 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L26' title='void ReleasePostTests.TidyLines_TrailingWhitespace_KeepsOnlyAHardBreak(string text, string expected)'>26</a> | 63 | 1 :heavy_check_mark: | 0 | 3 | 16 / 11 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.cs#L15' title='string ReleasePostTests.tmp'>15</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L257' title='string ReleasePostTests.Touch(params string[] parts)'>257</a> | 78 | 1 :heavy_check_mark: | 0 | 3 | 9 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L631' title='TheoryData<string, string> ReleasePostTests.Unescapes'>631</a> | 79 | 0 :heavy_check_mark: | 0 | 2 | 7 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L340' title='List<string> ReleasePostTests.UnresolvedAdrLinks(string text, string root)'>340</a> | 78 | 2 :heavy_check_mark: | 0 | 4 | 4 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L522' title='TheoryData<string, string> ReleasePostTests.UnsafeLinks'>522</a> | 75 | 0 :heavy_check_mark: | 0 | 2 | 32 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Lint.cs#L165' title='void ReleasePostTests.UpdateBlogIndex_Index_StartsWithAnH1()'>165</a> | 78 | 1 :heavy_check_mark: | 0 | 2 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L79' title='void ReleasePostTests.UpdateBlogIndex_OldStyleSeparator_ReplacesIt()'>79</a> | 70 | 1 :heavy_check_mark: | 0 | 2 | 10 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L54' title='void ReleasePostTests.UpdateBlogIndex_TitleMentioningADate_KeepsThePost()'>54</a> | 65 | 2 :heavy_check_mark: | 0 | 2 | 13 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L192' title='void ReleasePostTests.UpdateBlogIndex_TitleWhoseBackticksPairDifferently_CannotCloseItsLink()'>192</a> | 73 | 1 :heavy_check_mark: | 0 | 3 | 11 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L87' title='void ReleasePostTests.UpdateBlogIndex_TitleWithABracket_CannotCloseItsLinkEarly()'>87</a> | 75 | 1 :heavy_check_mark: | 0 | 3 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L544' title='void ReleasePostTests.UpdateBlogIndex_TitleWithAUnicodeSeparator_KeepsItsRow(string separator)'>544</a> | 60 | 2 :heavy_check_mark: | 0 | 3 | 18 / 12 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sanitizer.cs#L168' title='void ReleasePostTests.UpdateReadme_CodeWithBlankLines_KeepsThem()'>168</a> | 79 | 1 :heavy_check_mark: | 0 | 2 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Port.cs#L71' title='void ReleasePostTests.UpdateTables_Files_ReadsThemAsPathReadTextDoes()'>71</a> | 60 | 1 :heavy_check_mark: | 0 | 9 | 16 / 12 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L366' title='void ReleasePostTests.UpdateTables_NoNewRelease_ListsTheExistingReleases()'>366</a> | 70 | 1 :heavy_check_mark: | 0 | 7 | 10 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Tables.cs#L173' title='void ReleasePostTests.UpdateTables_RealPagesSiteTwice_LeavesItUnchanged()'>173</a> | 63 | 3 :heavy_check_mark: | 0 | 8 | 16 / 9 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Command.cs#L20' title='string ReleasePostTests.UsageLine'>20</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Port.cs#L153' title='void ReleasePostTests.VersionKey_Version_ReadsItAsPythonsDigitClassAndIntDo(string tag, int major, int minor, int patch)'>153</a> | 64 | 1 :heavy_check_mark: | 0 | 5 | 13 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L165' title='Task<(string Post, int Exit, string Output)> ReleasePostTests.WriteAndCheckPost(string body, string? title = null)'>165</a> | 56 | 2 :heavy_check_mark: | 0 | 11 | 26 / 15 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L266' title='Task ReleasePostTests.WritePost_CodeInAQuoteOrAList_PassesCheckBlogPostsSh(string body)'>266</a> | 64 | 1 :heavy_check_mark: | 0 | 8 | 18 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L278' title='Task ReleasePostTests.WritePost_DestinationWithABackslashEscape_IsLeftForTheCheckToFail()'>278</a> | 73 | 1 :heavy_check_mark: | 0 | 7 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L248' title='Task ReleasePostTests.WritePost_LinkInTheTitle_PassesCheckBlogPostsSh(string title)'>248</a> | 72 | 1 :heavy_check_mark: | 0 | 7 | 12 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L235' title='Task ReleasePostTests.WritePost_LinkKind_ResolvesAndPassesCheckBlogPostsSh(string body, string expected)'>235</a> | 47 | 1 :heavy_check_mark: | 0 | 8 | 52 / 34 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L156' title='Task ReleasePostTests.WritePost_RepoRelativeLinks_PassesCheckBlogPostsSh()'>156</a> | 82 | 1 :heavy_check_mark: | 0 | 7 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Links.cs#L140' title='void ReleasePostTests.WritePost_RepoRelativeLinks_PassesTheBlogPostCheck()'>140</a> | 62 | 1 :heavy_check_mark: | 0 | 8 | 15 / 11 |

<a href="#ReleasePostTests-class-diagram">:link: to `ReleasePostTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="releaseposttimingcollection">
    ReleasePostTimingCollection :question:
  </strong>
</summary>
<br>

- The `ReleasePostTimingCollection` contains 0 members.
- 6 total lines of source code.
- Approximately 2 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#ReleasePostTimingCollection-class-diagram">:link: to `ReleasePostTimingCollection` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="releaseposttimingtests">
    ReleasePostTimingTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ReleasePostTimingTests` contains 6 members.
- 54 total lines of source code.
- Approximately 28 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTimingTests.cs#L17' title='void ReleasePostTimingTests.AssertLinear(Func<int, string> shape, Action<string> scan)'>17</a> | 62 | 2 :heavy_check_mark: | 0 | 4 | 20 / 10 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTimingTests.cs#L52' title='TheoryData<int> ReleasePostTimingTests.LinkShapeIndexes'>52</a> | 87 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTimingTests.cs#L53' title='Func<int, string>[] ReleasePostTimingTests.LinkShapes'>53</a> | 71 | 0 :heavy_check_mark: | 0 | 1 | 6 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTimingTests.cs#L38' title='void ReleasePostTimingTests.NestHeadings_DeepNestingAndLength_StaysLinear(int shape)'>38</a> | 80 | 1 :heavy_check_mark: | 0 | 7 | 4 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTimingTests.cs#L63' title='void ReleasePostTimingTests.RepoLinks_ManyLinkClosersInOneParagraph_StaysLinear(int shape)'>63</a> | 80 | 1 :heavy_check_mark: | 0 | 5 | 4 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTimingTests.cs#L43' title='void ReleasePostTimingTests.SanitizeAndRebase_FindingCode_StaysLinear(int shape)'>43</a> | 77 | 1 :heavy_check_mark: | 0 | 7 | 8 / 4 |

<a href="#ReleasePostTimingTests-class-diagram">:link: to `ReleasePostTimingTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="releasequeuetests">
    ReleaseQueueTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ReleaseQueueTests` contains 24 members.
- 190 total lines of source code.
- Approximately 69 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L187' title='ReleaseQueueTests.ReleaseQueueTests()'>187</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 2 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L191' title='List<JsonNode?> ReleaseQueueTests.ClosedPullsPage(int page)'>191</a> | 79 | 2 :heavy_check_mark: | 0 | 6 | 5 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L179' title='void ReleaseQueueTests.CutoffRelease_NoRelease_ReturnsNull()'>179</a> | 92 | 1 :heavy_check_mark: | 0 | 6 | 5 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L171' title='void ReleaseQueueTests.CutoffRelease_PublishedReleases_ReturnsTheNewestByVersion()'>171</a> | 81 | 1 :heavy_check_mark: | 0 | 6 | 9 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L189' title='List<int> ReleaseQueueTests.Fetched'>189</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L28' title='List<BigInteger> ReleaseQueueTests.List(params long[] numbers)'>28</a> | 90 | 1 :heavy_check_mark: | 0 | 5 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L24' title='bool ReleaseQueueTests.NeverContained(string sha)'>24</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L31' title='Dictionary<string, int> ReleaseQueueTests.OrderOf(IEnumerable<JsonObject> pulls)'>31</a> | 75 | 1 :heavy_check_mark: | 0 | 6 | 4 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L12' title='JsonObject ReleaseQueueTests.Pull(long number, string? mergedAt, string? title = null, string? sha = null, string? updatedAt = null, string? author = null)'>12</a> | 64 | 5 :heavy_check_mark: | 0 | 3 | 9 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L35' title='List<BigInteger> ReleaseQueueTests.Queue(IEnumerable<JsonObject> pulls, HashSet<BigInteger> released, Func<string, bool> inCutoff, bool hasCutoff, long? trigger = null, JsonObject? triggerPull = null, Dictionary<string, int>? mainOrder = null)'>35</a> | 71 | 1 :heavy_check_mark: | 0 | 8 | 3 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L63' title='void ReleaseQueueTests.Queue_DependabotMerge_FoldsItIntoTheNextRelease()'>63</a> | 71 | 1 :heavy_check_mark: | 0 | 6 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L77' title='void ReleaseQueueTests.Queue_DependabotPrFetchedOnItsOwn_FoldsItIn()'>77</a> | 67 | 1 :heavy_check_mark: | 0 | 6 | 12 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L160' title='void ReleaseQueueTests.Queue_ListedMergeMissingFromMain_StopsTheRun()'>160</a> | 74 | 1 :heavy_check_mark: | 0 | 7 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L112' title='void ReleaseQueueTests.Queue_ListingMissedTheTriggeringPr_StillQueuesIt()'>112</a> | 74 | 1 :heavy_check_mark: | 0 | 8 | 10 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L102' title='void ReleaseQueueTests.Queue_NoRelease_QueuesOnlyTheTriggeringPr()'>102</a> | 78 | 1 :heavy_check_mark: | 0 | 6 | 9 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L131' title='void ReleaseQueueTests.Queue_OlderOwedPrAndManuallyTriggeredNewerOne_PutsTheOlderFirst()'>131</a> | 82 | 1 :heavy_check_mark: | 0 | 6 | 8 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L90' title='void ReleaseQueueTests.Queue_PrsInsideTheCutoffRelease_LeavesThemOut()'>90</a> | 74 | 1 :heavy_check_mark: | 0 | 6 | 11 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L148' title='void ReleaseQueueTests.Queue_PrsMergedInTheSameSecond_FollowsTheirOrderOnMain()'>148</a> | 73 | 1 :heavy_check_mark: | 0 | 6 | 11 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L50' title='void ReleaseQueueTests.Queue_ReleasedAndSkipReleasePrs_LeavesThemOut()'>50</a> | 81 | 1 :heavy_check_mark: | 0 | 7 | 12 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L123' title='void ReleaseQueueTests.Queue_ReleasedTriggeringPr_DoesNotQueueItAgain()'>123</a> | 83 | 1 :heavy_check_mark: | 0 | 7 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L140' title='void ReleaseQueueTests.Queue_UnmergedPrs_LeavesThemOut()'>140</a> | 82 | 1 :heavy_check_mark: | 0 | 7 | 7 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L42' title='void ReleaseQueueTests.Queue_UnreleasedPrs_QueuesThemOldestMergeFirst()'>42</a> | 81 | 1 :heavy_check_mark: | 0 | 6 | 9 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L22' title='JsonObject ReleaseQueueTests.Release(string tag, long? pr)'>22</a> | 90 | 2 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/ReleaseQueue/ReleaseQueueTests.cs#L26' title='HashSet<BigInteger> ReleaseQueueTests.Set(params long[] numbers)'>26</a> | 90 | 1 :heavy_check_mark: | 0 | 5 | 1 / 2 |

<a href="#ReleaseQueueTests-class-diagram">:link: to `ReleaseQueueTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="detectchangestests-repo">
    DetectChangesTests.Repo :heavy_check_mark:
  </strong>
</summary>
<br>

- The `DetectChangesTests.Repo` contains 7 members.
- 38 total lines of source code.
- Approximately 19 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L37' title='Repo.Repo()'>37</a> | 64 | 1 :heavy_check_mark: | 0 | 1 | 10 / 8 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L35' title='string Repo.Base'>35</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L48' title='void Repo.Commit(string message = "change")'>48</a> | 75 | 1 :heavy_check_mark: | 0 | 0 | 5 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L62' title='void Repo.Dispose()'>62</a> | 86 | 1 :heavy_check_mark: | 0 | 1 | 5 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L55' title='string Repo.Output(string text = "")'>55</a> | 75 | 1 :heavy_check_mark: | 0 | 1 | 7 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L34' title='string Repo.outputs'>34</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/DetectChanges/DetectChangesTests.cs#L33' title='string Repo.Path'>33</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |

<a href="#DetectChangesTests.Repo-class-diagram">:link: to `DetectChangesTests.Repo` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="securityaudittests">
    SecurityAuditTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SecurityAuditTests` contains 8 members.
- 21 total lines of source code.
- Approximately 6 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditTests.cs#L19' title='JsonNode SecurityAuditTests.Baseline()'>19</a> | 94 | 1 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditTests.cs#L17' title='void SecurityAuditTests.Dispose()'>17</a> | 97 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditTests.cs#L21' title='ApiResponse SecurityAuditTests.Ok(string json)'>21</a> | 95 | 1 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditTests.cs#L13' title='string SecurityAuditTests.Planted'>13</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditTests.cs#L11' title='string SecurityAuditTests.Repository'>11</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditTests.cs#L23' title='ApiResponse SecurityAuditTests.Status(int status, string message)'>23</a> | 95 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditTests.cs#L25' title='string SecurityAuditTests.StatusChecks'>25</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditTests.cs#L15' title='string SecurityAuditTests.tmp'>15</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |

<a href="#SecurityAuditTests-class-diagram">:link: to `SecurityAuditTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="securityauditworkflowtests">
    SecurityAuditWorkflowTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SecurityAuditWorkflowTests` contains 20 members.
- 135 total lines of source code.
- Approximately 74 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L12' title='string SecurityAuditWorkflowTests.AuditToken'>12</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L109' title='void SecurityAuditWorkflowTests.AuditToken_IsOnlyInTheAuditStepsEnv()'>109</a> | 65 | 1 :heavy_check_mark: | 0 | 8 | 12 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L88' title='void SecurityAuditWorkflowTests.Checkout_KeepsNoCredentials()'>88</a> | 75 | 1 :heavy_check_mark: | 0 | 6 | 8 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L27' title='YamlNode? SecurityAuditWorkflowTests.Child(YamlNode node, string key)'>27</a> | 90 | 3 :heavy_check_mark: | 0 | 6 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L77' title='void SecurityAuditWorkflowTests.EveryAction_IsPinnedToAFullShaWithItsVersion()'>77</a> | 63 | 2 :heavy_check_mark: | 0 | 8 | 10 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L35' title='YamlMappingNode SecurityAuditWorkflowTests.Job()'>35</a> | 75 | 1 :heavy_check_mark: | 0 | 7 | 7 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L68' title='void SecurityAuditWorkflowTests.Job_RunsInTheSecurityAuditEnvironment_WithATimeoutAndOneRunAtATime()'>68</a> | 76 | 2 :heavy_check_mark: | 0 | 6 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L32' title='Dictionary<string, string> SecurityAuditWorkflowTests.Map(YamlNode? node)'>32</a> | 79 | 4 :heavy_check_mark: | 0 | 6 | 2 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L59' title='void SecurityAuditWorkflowTests.Permissions_NoneAtTheTop_ReadContentsAndWriteIssuesOnTheJob()'>59</a> | 77 | 1 :heavy_check_mark: | 0 | 6 | 8 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L15' title='Regex SecurityAuditWorkflowTests.PinnedUses()'>15</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L20' title='YamlMappingNode SecurityAuditWorkflowTests.Root()'>20</a> | 80 | 1 :heavy_check_mark: | 0 | 5 | 6 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L97' title='void SecurityAuditWorkflowTests.RunSteps_InterpolateNoExpressionAndNeverReadAToken()'>97</a> | 65 | 1 :heavy_check_mark: | 0 | 4 | 11 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L45' title='YamlMappingNode SecurityAuditWorkflowTests.Step(string name)'>45</a> | 85 | 1 :heavy_check_mark: | 0 | 3 | 1 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L43' title='List<YamlMappingNode> SecurityAuditWorkflowTests.Steps()'>43</a> | 96 | 1 :heavy_check_mark: | 0 | 8 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L30' title='string SecurityAuditWorkflowTests.Text(YamlNode node, string key)'>30</a> | 90 | 3 :heavy_check_mark: | 0 | 4 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L122' title='void SecurityAuditWorkflowTests.TrackStep_UsesTheJobToken_AndTheAuditStepDoesNot()'>122</a> | 71 | 1 :heavy_check_mark: | 0 | 6 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L48' title='void SecurityAuditWorkflowTests.Triggers_AreAWeeklyScheduleAndWorkflowDispatchOnly()'>48</a> | 70 | 1 :heavy_check_mark: | 0 | 8 | 10 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L18' title='Regex SecurityAuditWorkflowTests.WeeklyCron()'>18</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L133' title='void SecurityAuditWorkflowTests.Workflow_HasNoPullRequestTargetOrWriteAllOrSecretsInherit()'>133</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 9 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/SecurityAudit/SecurityAuditWorkflowTests.cs#L11' title='string SecurityAuditWorkflowTests.WorkflowFile'>11</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#SecurityAuditWorkflowTests-class-diagram">:link: to `SecurityAuditWorkflowTests` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

<details>
<summary>
  <strong id="checkcentralpinstests-stand">
    CheckCentralPinsTests.Stand :heavy_check_mark:
  </strong>
</summary>
<br>

- The `CheckCentralPinsTests.Stand` contains 11 members.
- 34 total lines of source code.
- Approximately 11 lines of executable code.
- The highest cyclomatic complexity is 3 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L78' title='List<SafeFileHandle> Stand.Handles'>78</a> | 93 | 0 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L91' title='List<Entry> Stand.List(string folder)'>91</a> | 85 | 2 :heavy_check_mark: | 0 | 6 | 5 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L76' title='Action<string>? Stand.Listed'>76</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L80' title='Stat Stand.LStat(string path)'>80</a> | 92 | 3 :heavy_check_mark: | 0 | 5 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L82' title='SafeFileHandle Stand.Open(string path)'>82</a> | 78 | 3 :heavy_check_mark: | 0 | 6 | 6 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L74' title='Func<string, SafeFileHandle?>? Stand.Opened'>74</a> | 100 | 0 :heavy_check_mark: | 0 | 3 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L77' title='Action<List<string>>? Stand.Sorted'>77</a> | 100 | 0 :heavy_check_mark: | 0 | 3 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L97' title='List<string> Stand.SortedValues(IEnumerable<string> values)'>97</a> | 81 | 2 :heavy_check_mark: | 0 | 6 | 6 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L73' title='Func<string, Stat?>? Stand.Stat'>73</a> | 100 | 0 :heavy_check_mark: | 0 | 3 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L75' title='Func<SafeFileHandle, FileHandleType?>? Stand.Type'>75</a> | 100 | 0 :heavy_check_mark: | 0 | 4 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/CheckCentralPins/CheckCentralPinsTests.cs#L89' title='FileHandleType Stand.TypeOf(SafeFileHandle handle)'>89</a> | 92 | 3 :heavy_check_mark: | 0 | 6 | 1 / 1 |

<a href="#CheckCentralPinsTests.Stand-class-diagram">:link: to `CheckCentralPinsTests.Stand` class diagram</a>

<a href="#baseline-tests">:top: back to Baseline.Tests</a>

</details>

</details>

<details>
<summary>
  <strong id="scripts-tests-unit-wiring">
    Scripts.Tests.Unit.Wiring :heavy_check_mark:
  </strong>
</summary>
<br>

The `Scripts.Tests.Unit.Wiring` namespace contains 1 named types.

- 1 named types.
- 35 total lines of source code.
- Approximately 15 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="solutionwiringtests">
    SolutionWiringTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SolutionWiringTests` contains 3 members.
- 32 total lines of source code.
- Approximately 15 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Wiring/SolutionWiringTests.cs#L28' title='void SolutionWiringTests.DiscoverTestsList_RepoRoot_ListsBothScriptTestProjects()'>28</a> | 70 | 1 :heavy_check_mark: | 0 | 5 | 11 / 6 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Wiring/SolutionWiringTests.cs#L11' title='TheoryData<string> SolutionWiringTests.ScriptTestProjects'>11</a> | 98 | 2 :heavy_check_mark: | 0 | 2 | 3 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/Scripts.Tests.Unit/Wiring/SolutionWiringTests.cs#L17' title='void SolutionWiringTests.Slnx_ScriptTestProject_IsListedUnderTheTestsFolder(string project)'>17</a> | 67 | 1 :heavy_check_mark: | 0 | 6 | 11 / 7 |

<a href="#SolutionWiringTests-class-diagram">:link: to `SolutionWiringTests` class diagram</a>

<a href="#scripts-tests-unit-wiring">:top: back to Scripts.Tests.Unit.Wiring</a>

</details>

</details>

<a href="#scripts-tests-unit">:top: back to Scripts.Tests.Unit</a>

<div id='ui-tests-e2e'></div>

## UI.Tests.E2E :heavy_check_mark:

The *UI.Tests.E2E.csproj* project file contains:

- 2 namespaces.
- 11 named types.
- 729 total lines of source code.
- Approximately 103 lines of executable code.
- The highest cyclomatic complexity is 6 :heavy_check_mark:.

<details>
<summary>
  <strong id="ui-tests-e2e">
    UI.Tests.E2E :question:
  </strong>
</summary>
<br>

The `UI.Tests.E2E` namespace contains 7 named types.

- 7 named types.
- 355 total lines of source code.
- Approximately 14 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

<details>
<summary>
  <strong id="authenticationtests">
    AuthenticationTests :question:
  </strong>
</summary>
<br>

- The `AuthenticationTests` contains 0 members.
- 2 total lines of source code.
- Approximately 2 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#AuthenticationTests-class-diagram">:link: to `AuthenticationTests` class diagram</a>

<a href="#ui-tests-e2e">:top: back to UI.Tests.E2E</a>

</details>

<details>
<summary>
  <strong id="homediagnosticstests">
    HomeDiagnosticsTests :question:
  </strong>
</summary>
<br>

- The `HomeDiagnosticsTests` contains 0 members.
- 2 total lines of source code.
- Approximately 2 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#HomeDiagnosticsTests-class-diagram">:link: to `HomeDiagnosticsTests` class diagram</a>

<a href="#ui-tests-e2e">:top: back to UI.Tests.E2E</a>

</details>

<details>
<summary>
  <strong id="homestylingtests">
    HomeStylingTests :question:
  </strong>
</summary>
<br>

- The `HomeStylingTests` contains 0 members.
- 2 total lines of source code.
- Approximately 2 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#HomeStylingTests-class-diagram">:link: to `HomeStylingTests` class diagram</a>

<a href="#ui-tests-e2e">:top: back to UI.Tests.E2E</a>

</details>

<details>
<summary>
  <strong id="navigationtests">
    NavigationTests :question:
  </strong>
</summary>
<br>

- The `NavigationTests` contains 0 members.
- 2 total lines of source code.
- Approximately 2 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#NavigationTests-class-diagram">:link: to `NavigationTests` class diagram</a>

<a href="#ui-tests-e2e">:top: back to UI.Tests.E2E</a>

</details>

<details>
<summary>
  <strong id="notfoundtests">
    NotFoundTests :question:
  </strong>
</summary>
<br>

- The `NotFoundTests` contains 0 members.
- 2 total lines of source code.
- Approximately 2 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#NotFoundTests-class-diagram">:link: to `NotFoundTests` class diagram</a>

<a href="#ui-tests-e2e">:top: back to UI.Tests.E2E</a>

</details>

<details>
<summary>
  <strong id="palettetests">
    PaletteTests :question:
  </strong>
</summary>
<br>

- The `PaletteTests` contains 0 members.
- 2 total lines of source code.
- Approximately 2 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#PaletteTests-class-diagram">:link: to `PaletteTests` class diagram</a>

<a href="#ui-tests-e2e">:top: back to UI.Tests.E2E</a>

</details>

<details>
<summary>
  <strong id="themetests">
    ThemeTests :question:
  </strong>
</summary>
<br>

- The `ThemeTests` contains 0 members.
- 2 total lines of source code.
- Approximately 2 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#ThemeTests-class-diagram">:link: to `ThemeTests` class diagram</a>

<a href="#ui-tests-e2e">:top: back to UI.Tests.E2E</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-e2e-fixtures">
    UI.Tests.E2E.Fixtures :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.E2E.Fixtures` namespace contains 4 named types.

- 4 named types.
- 374 total lines of source code.
- Approximately 89 lines of executable code.
- The highest cyclomatic complexity is 6 :heavy_check_mark:.

<details>
<summary>
  <strong id="webappfixture-pendingcontext">
    WebAppFixture.PendingContext :heavy_check_mark:
  </strong>
</summary>
<br>

- The `WebAppFixture.PendingContext` contains 3 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L327' title='PendingContext.PendingContext(IBrowserContext Context, string TraceName)'>327</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L327' title='IBrowserContext PendingContext.Context'>327</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L327' title='string PendingContext.TraceName'>327</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |

<a href="#WebAppFixture.PendingContext-class-diagram">:link: to `WebAppFixture.PendingContext` class diagram</a>

<a href="#ui-tests-e2e-fixtures">:top: back to UI.Tests.E2E.Fixtures</a>

</details>

<details>
<summary>
  <strong id="webappcollectiondefinition">
    WebAppCollectionDefinition :heavy_check_mark:
  </strong>
</summary>
<br>

- The `WebAppCollectionDefinition` contains 1 members.
- 12 total lines of source code.
- Approximately 3 lines of executable code.
- The highest cyclomatic complexity is 0 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppCollectionDefinition.cs#L22' title='string WebAppCollectionDefinition.Name'>22</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#WebAppCollectionDefinition-class-diagram">:link: to `WebAppCollectionDefinition` class diagram</a>

<a href="#ui-tests-e2e-fixtures">:top: back to UI.Tests.E2E.Fixtures</a>

</details>

<details>
<summary>
  <strong id="webappfixture">
    WebAppFixture :heavy_check_mark:
  </strong>
</summary>
<br>

- The `WebAppFixture` contains 24 members.
- 309 total lines of source code.
- Approximately 83 lines of executable code.
- The highest cyclomatic complexity is 6 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L56' title='DistributedApplication? WebAppFixture._application'>56</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L59' title='Uri? WebAppFixture._baseAddress'>59</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L58' title='IBrowser? WebAppFixture._browser'>58</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L47' title='bool WebAppFixture._captureTraces'>47</a> | 91 | 0 :heavy_check_mark: | 0 | 1 | 2 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L54' title='int WebAppFixture._pageSequence'>54</a> | 100 | 0 :heavy_check_mark: | 0 | 0 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L52' title='List<PendingContext> WebAppFixture._pendingContexts'>52</a> | 93 | 0 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L51' title='object WebAppFixture._pendingContextsLock'>51</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L57' title='IPlaywright? WebAppFixture._playwright'>57</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L69' title='string WebAppFixture.Auth0Domain'>69</a> | 100 | 2 :heavy_check_mark: | 0 | 0 | 4 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L64' title='Uri WebAppFixture.BaseAddress'>64</a> | 95 | 4 :heavy_check_mark: | 0 | 5 | 4 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L270' title='ValueTask WebAppFixture.ClosePendingContextAsync(PendingContext pending)'>270</a> | 66 | 3 :heavy_check_mark: | 0 | 6 | 38 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L80' title='Task<WebAppPage> WebAppFixture.CreatePageAsync(CancellationToken cancellationToken)'>80</a> | 58 | 3 :heavy_check_mark: | 0 | 14 | 42 / 14 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L174' title='ValueTask WebAppFixture.DisposeAsync()'>174</a> | 55 | 6 :heavy_check_mark: | 0 | 13 | 70 / 20 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L39' title='string WebAppFixture.HotReloadSettingsRoute'>39</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L124' title='ValueTask WebAppFixture.InitializeAsync()'>124</a> | 55 | 2 :heavy_check_mark: | 0 | 11 | 47 / 18 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L239' title='Task WebAppFixture.InstallChromiumAsync()'>239</a> | 64 | 2 :heavy_check_mark: | 0 | 7 | 32 / 10 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L33' title='int WebAppFixture.MaxTraceNameLength'>33</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L37' title='string WebAppFixture.PlaceholderAuth0Domain'>37</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L44' title='string WebAppFixture.s_artifactsDirectory'>44</a> | 91 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L28' title='TimeSpan WebAppFixture.s_installTimeout'>28</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L29' title='TimeSpan WebAppFixture.s_startupTimeout'>29</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L41' title='Regex WebAppFixture.s_unsafeTraceNameCharacters'>41</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L309' title='string WebAppFixture.TraceName()'>309</a> | 66 | 4 :heavy_check_mark: | 0 | 4 | 17 / 7 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppFixture.cs#L74' title='bool WebAppFixture.UsesPlaceholderAuth0'>74</a> | 100 | 2 :heavy_check_mark: | 0 | 0 | 4 / 1 |

<a href="#WebAppFixture-class-diagram">:link: to `WebAppFixture` class diagram</a>

<a href="#ui-tests-e2e-fixtures">:top: back to UI.Tests.E2E.Fixtures</a>

</details>

<details>
<summary>
  <strong id="webapppage">
    WebAppPage :heavy_check_mark:
  </strong>
</summary>
<br>

- The `WebAppPage` contains 4 members.
- 28 total lines of source code.
- Approximately 3 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppPage.cs#L19' title='Func<ValueTask> WebAppPage._closeContextAsync'>19</a> | 100 | 0 :heavy_check_mark: | 0 | 2 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppPage.cs#L21' title='WebAppPage.WebAppPage(IPage page, Func<ValueTask> closeContextAsync)'>21</a> | 85 | 1 :heavy_check_mark: | 0 | 3 | 5 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppPage.cs#L35' title='ValueTask WebAppPage.DisposeAsync()'>35</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 7 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.E2E/Fixtures/WebAppPage.cs#L30' title='IPage WebAppPage.Page'>30</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 4 / 0 |

<a href="#WebAppPage-class-diagram">:link: to `WebAppPage` class diagram</a>

<a href="#ui-tests-e2e-fixtures">:top: back to UI.Tests.E2E.Fixtures</a>

</details>

</details>

<a href="#ui-tests-e2e">:top: back to UI.Tests.E2E</a>

<div id='ui-tests-integration'></div>

## UI.Tests.Integration :heavy_check_mark:

The *UI.Tests.Integration.csproj* project file contains:

- 8 namespaces.
- 23 named types.
- 1,806 total lines of source code.
- Approximately 586 lines of executable code.
- The highest cyclomatic complexity is 6 :heavy_check_mark:.

<details>
<summary>
  <strong id="ui-tests-integration-components-features-admin">
    UI.Tests.Integration.Components.Features.Admin :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Integration.Components.Features.Admin` namespace contains 2 named types.

- 2 named types.
- 137 total lines of source code.
- Approximately 45 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

<details>
<summary>
  <strong id="adminnavlinktests">
    AdminNavLinkTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `AdminNavLinkTests` contains 5 members.
- 62 total lines of source code.
- Approximately 20 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Admin/AdminNavLinkTests.cs#L18' title='UiWebApplicationFactory AdminNavLinkTests._factory'>18</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Admin/AdminNavLinkTests.cs#L20' title='AdminNavLinkTests.AdminNavLinkTests(UiWebApplicationFactory factory)'>20</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Admin/AdminNavLinkTests.cs#L28' title='Task AdminNavLinkTests.GetHome_Admin_ShowsAdminLink()'>28</a> | 68 | 1 :heavy_check_mark: | 0 | 8 | 17 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Admin/AdminNavLinkTests.cs#L46' title='Task AdminNavLinkTests.GetHome_User_HidesAdminLink()'>46</a> | 70 | 1 :heavy_check_mark: | 0 | 8 | 16 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Admin/AdminNavLinkTests.cs#L63' title='Task AdminNavLinkTests.GetHome_Visitor_HidesAdminLink()'>63</a> | 73 | 1 :heavy_check_mark: | 0 | 7 | 15 / 5 |

<a href="#AdminNavLinkTests-class-diagram">:link: to `AdminNavLinkTests` class diagram</a>

<a href="#ui-tests-integration-components-features-admin">:top: back to UI.Tests.Integration.Components.Features.Admin</a>

</details>

<details>
<summary>
  <strong id="adminpagetests">
    AdminPageTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `AdminPageTests` contains 5 members.
- 69 total lines of source code.
- Approximately 25 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Admin/AdminPageTests.cs#L23' title='UiWebApplicationFactory AdminPageTests._factory'>23</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Admin/AdminPageTests.cs#L25' title='AdminPageTests.AdminPageTests(UiWebApplicationFactory factory)'>25</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Admin/AdminPageTests.cs#L73' title='Task AdminPageTests.GetAdmin_Admin_ReturnsOkShowingAdminPage()'>73</a> | 68 | 1 :heavy_check_mark: | 0 | 8 | 17 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Admin/AdminPageTests.cs#L55' title='Task AdminPageTests.GetAdmin_UserWithoutAdminRole_ReturnsForbiddenShowingAccessDeniedPage()'>55</a> | 68 | 1 :heavy_check_mark: | 0 | 8 | 17 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Admin/AdminPageTests.cs#L33' title='Task AdminPageTests.GetAdmin_Visitor_IsChallengedBackToAdmin()'>33</a> | 65 | 1 :heavy_check_mark: | 0 | 13 | 21 / 9 |

<a href="#AdminPageTests-class-diagram">:link: to `AdminPageTests` class diagram</a>

<a href="#ui-tests-integration-components-features-admin">:top: back to UI.Tests.Integration.Components.Features.Admin</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-integration-components-features-authentication">
    UI.Tests.Integration.Components.Features.Authentication :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Integration.Components.Features.Authentication` namespace contains 10 named types.

- 10 named types.
- 666 total lines of source code.
- Approximately 223 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

<details>
<summary>
  <strong id="accessdeniedendpointtests">
    AccessDeniedEndpointTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `AccessDeniedEndpointTests` contains 3 members.
- 26 total lines of source code.
- Approximately 6 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/AccessDeniedEndpointTests.cs#L19' title='HttpClient AccessDeniedEndpointTests._client'>19</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/AccessDeniedEndpointTests.cs#L21' title='AccessDeniedEndpointTests.AccessDeniedEndpointTests(UiWebApplicationFactory factory)'>21</a> | 88 | 1 :heavy_check_mark: | 0 | 3 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/AccessDeniedEndpointTests.cs#L29' title='Task AccessDeniedEndpointTests.GetAccessDenied_ReturnsForbiddenWithAccessDeniedText()'>29</a> | 77 | 1 :heavy_check_mark: | 0 | 6 | 14 / 4 |

<a href="#AccessDeniedEndpointTests-class-diagram">:link: to `AccessDeniedEndpointTests` class diagram</a>

<a href="#ui-tests-integration-components-features-authentication">:top: back to UI.Tests.Integration.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="adminpolicytests">
    AdminPolicyTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `AdminPolicyTests` contains 5 members.
- 65 total lines of source code.
- Approximately 23 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/AdminPolicyTests.cs#L27' title='UiWebApplicationFactory AdminPolicyTests._factory'>27</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/AdminPolicyTests.cs#L29' title='AdminPolicyTests.AdminPolicyTests(UiWebApplicationFactory factory)'>29</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/AdminPolicyTests.cs#L72' title='Task<AuthorizationResult> AdminPolicyTests.AuthorizeAgainstAdminPolicyAsync(IServiceProvider services, string roleClaimType, string? roleClaimValue)'>72</a> | 66 | 2 :heavy_check_mark: | 0 | 11 | 17 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/AdminPolicyTests.cs#L41' title='Task AdminPolicyTests.AuthorizeAsync_AdminPolicy_MatchesConfiguredRoleClaim(string? roleClaimValue, bool expectedSuccess)'>41</a> | 69 | 1 :heavy_check_mark: | 0 | 9 | 18 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/AdminPolicyTests.cs#L56' title='Task AdminPolicyTests.AuthorizeAsync_CustomRoleClaimType_MatchesAdminPolicy()'>56</a> | 70 | 1 :heavy_check_mark: | 0 | 9 | 16 / 6 |

<a href="#AdminPolicyTests-class-diagram">:link: to `AdminPolicyTests` class diagram</a>

<a href="#ui-tests-integration-components-features-authentication">:top: back to UI.Tests.Integration.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="secretleaktests-capturingloggerprovider-capturinglogger">
    SecretLeakTests.CapturingLoggerProvider.CapturingLogger :question:
  </strong>
</summary>
<br>

- The `SecretLeakTests.CapturingLoggerProvider.CapturingLogger` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#SecretLeakTests.CapturingLoggerProvider.CapturingLogger-class-diagram">:link: to `SecretLeakTests.CapturingLoggerProvider.CapturingLogger` class diagram</a>

<a href="#ui-tests-integration-components-features-authentication">:top: back to UI.Tests.Integration.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="secretleaktests-capturingloggerprovider">
    SecretLeakTests.CapturingLoggerProvider :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SecretLeakTests.CapturingLoggerProvider` contains 6 members.
- 24 total lines of source code.
- Approximately 5 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/SecretLeakTests.cs#L113' title='IDisposable? CapturingLoggerProvider.BeginScope<TState>(TState state)'>113</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/SecretLeakTests.cs#L105' title='ILogger CapturingLoggerProvider.CreateLogger(string categoryName)'>105</a> | 100 | 1 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/SecretLeakTests.cs#L107' title='void CapturingLoggerProvider.Dispose()'>107</a> | 100 | 1 :heavy_check_mark: | 0 | 0 | 3 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/SecretLeakTests.cs#L115' title='bool CapturingLoggerProvider.IsEnabled(LogLevel logLevel)'>115</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/SecretLeakTests.cs#L117' title='void CapturingLoggerProvider.Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)'>117</a> | 95 | 1 :heavy_check_mark: | 0 | 6 | 5 / 1 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/SecretLeakTests.cs#L103' title='ConcurrentQueue<string> CapturingLoggerProvider.Messages'>103</a> | 100 | 1 :heavy_check_mark: | 0 | 1 | 3 / 1 |

<a href="#SecretLeakTests.CapturingLoggerProvider-class-diagram">:link: to `SecretLeakTests.CapturingLoggerProvider` class diagram</a>

<a href="#ui-tests-integration-components-features-authentication">:top: back to UI.Tests.Integration.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="cookieredirecttests">
    CookieRedirectTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `CookieRedirectTests` contains 5 members.
- 69 total lines of source code.
- Approximately 22 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/CookieRedirectTests.cs#L23' title='UiWebApplicationFactory CookieRedirectTests._factory'>23</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/CookieRedirectTests.cs#L25' title='CookieRedirectTests.CookieRedirectTests(UiWebApplicationFactory factory)'>25</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/CookieRedirectTests.cs#L42' title='Task CookieRedirectTests.CookieRedirect_AbsoluteRedirectUri_SendsRelativeLocation(string redirectEvent, string pathBase)'>42</a> | 62 | 2 :heavy_check_mark: | 0 | 13 | 27 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/CookieRedirectTests.cs#L71' title='Task CookieRedirectTests.CookieRedirect_RelativeRedirectUri_SendsItUnchanged(string relativeUri)'>71</a> | 69 | 1 :heavy_check_mark: | 0 | 11 | 21 / 7 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/CookieRedirectTests.cs#L32' title='TheoryData<string, string> CookieRedirectTests.RedirectEvents'>32</a> | 94 | 2 :heavy_check_mark: | 0 | 2 | 7 / 2 |

<a href="#CookieRedirectTests-class-diagram">:link: to `CookieRedirectTests` class diagram</a>

<a href="#ui-tests-integration-components-features-authentication">:top: back to UI.Tests.Integration.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="loginendpointtests">
    LoginEndpointTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `LoginEndpointTests` contains 8 members.
- 103 total lines of source code.
- Approximately 35 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LoginEndpointTests.cs#L28' title='HttpClient LoginEndpointTests._client'>28</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LoginEndpointTests.cs#L27' title='UiWebApplicationFactory LoginEndpointTests._factory'>27</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LoginEndpointTests.cs#L30' title='LoginEndpointTests.LoginEndpointTests(UiWebApplicationFactory factory)'>30</a> | 80 | 1 :heavy_check_mark: | 0 | 4 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LoginEndpointTests.cs#L39' title='Task LoginEndpointTests.GetLogin_ChallengesAuth0WithConfiguredClientId()'>39</a> | 69 | 1 :heavy_check_mark: | 0 | 10 | 19 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LoginEndpointTests.cs#L77' title='Task LoginEndpointTests.GetLogin_LocalReturnUrl_IsPreservedInTheAuthorizeRedirect(string returnUrl)'>77</a> | 73 | 1 :heavy_check_mark: | 0 | 8 | 17 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LoginEndpointTests.cs#L96' title='Task LoginEndpointTests.GetLogin_NonLocalReturnUrl_IsReplacedWithRootInTheAuthorizeRedirect(string returnUrl)'>96</a> | 71 | 1 :heavy_check_mark: | 0 | 8 | 18 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LoginEndpointTests.cs#L59' title='Task LoginEndpointTests.GetLogin_RequestsAnAuthorizationCode()'>59</a> | 76 | 1 :heavy_check_mark: | 0 | 7 | 15 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LoginEndpointTests.cs#L111' title='Task<string> LoginEndpointTests.UnprotectRedirectUriAsync(HttpResponseMessage response)'>111</a> | 65 | 2 :heavy_check_mark: | 0 | 9 | 16 / 10 |

<a href="#LoginEndpointTests-class-diagram">:link: to `LoginEndpointTests` class diagram</a>

<a href="#ui-tests-integration-components-features-authentication">:top: back to UI.Tests.Integration.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="logoutendpointtests">
    LogoutEndpointTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `LogoutEndpointTests` contains 11 members.
- 132 total lines of source code.
- Approximately 45 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LogoutEndpointTests.cs#L22' title='UiWebApplicationFactory LogoutEndpointTests._factory'>22</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LogoutEndpointTests.cs#L24' title='LogoutEndpointTests.LogoutEndpointTests(UiWebApplicationFactory factory)'>24</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LogoutEndpointTests.cs#L32' title='Regex LogoutEndpointTests.AntiforgeryInputPattern()'>32</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LogoutEndpointTests.cs#L38' title='Task LogoutEndpointTests.GetLogout_ReturnsMethodNotAllowed()'>38</a> | 81 | 1 :heavy_check_mark: | 0 | 7 | 13 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LogoutEndpointTests.cs#L117' title='Task LogoutEndpointTests.PostLogout_CallerWithoutSessionOrToken_RedirectsToRootWithoutSigningOut(string? header, string? value)'>117</a> | 65 | 2 :heavy_check_mark: | 0 | 10 | 21 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LogoutEndpointTests.cs#L52' title='Task LogoutEndpointTests.PostLogout_SignedInUserWithoutAntiforgeryToken_RedirectsToRootWithoutSigningOut()'>52</a> | 75 | 1 :heavy_check_mark: | 0 | 9 | 14 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LogoutEndpointTests.cs#L92' title='Task LogoutEndpointTests.PostLogout_TokenFromEndedSession_RedirectsToRootWithoutSigningOut()'>92</a> | 67 | 1 :heavy_check_mark: | 0 | 13 | 20 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LogoutEndpointTests.cs#L67' title='Task LogoutEndpointTests.PostLogout_WithValidAntiforgeryToken_EndsTheAuth0SessionReturningToRoot()'>67</a> | 65 | 2 :heavy_check_mark: | 0 | 13 | 24 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LogoutEndpointTests.cs#L141' title='Task<string> LogoutEndpointTests.ScrapeLogoutTokenAsync(HttpClient client)'>141</a> | 72 | 1 :heavy_check_mark: | 0 | 7 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LogoutEndpointTests.cs#L134' title='void LogoutEndpointTests.ShouldRedirectToRootWithoutSigningOut(HttpResponseMessage response)'>134</a> | 83 | 1 :heavy_check_mark: | 0 | 3 | 6 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/LogoutEndpointTests.cs#L35' title='Regex LogoutEndpointTests.ValueAttributePattern()'>35</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |

<a href="#LogoutEndpointTests-class-diagram">:link: to `LogoutEndpointTests` class diagram</a>

<a href="#ui-tests-integration-components-features-authentication">:top: back to UI.Tests.Integration.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="navbartests">
    NavBarTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `NavBarTests` contains 5 members.
- 64 total lines of source code.
- Approximately 22 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/NavBarTests.cs#L18' title='UiWebApplicationFactory NavBarTests._factory'>18</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/NavBarTests.cs#L20' title='NavBarTests.NavBarTests(UiWebApplicationFactory factory)'>20</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/NavBarTests.cs#L46' title='Task NavBarTests.GetHome_User_ShowsLogOut()'>46</a> | 70 | 1 :heavy_check_mark: | 0 | 8 | 16 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/NavBarTests.cs#L63' title='Task NavBarTests.GetHome_User_ShowsWelcomeWithName()'>63</a> | 69 | 1 :heavy_check_mark: | 0 | 8 | 17 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/NavBarTests.cs#L28' title='Task NavBarTests.GetHome_Visitor_ShowsLogInAndNoLogOutOrWelcomeText()'>28</a> | 69 | 1 :heavy_check_mark: | 0 | 7 | 17 / 7 |

<a href="#NavBarTests-class-diagram">:link: to `NavBarTests` class diagram</a>

<a href="#ui-tests-integration-components-features-authentication">:top: back to UI.Tests.Integration.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="optionsvalidationtests">
    OptionsValidationTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `OptionsValidationTests` contains 5 members.
- 86 total lines of source code.
- Approximately 32 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/OptionsValidationTests.cs#L88' title='ServiceProvider OptionsValidationTests.ServicesWith(string key, string value)'>88</a> | 69 | 1 :heavy_check_mark: | 0 | 8 | 17 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/OptionsValidationTests.cs#L60' title='Task OptionsValidationTests.ValidateOnStart_Auth0DomainThatIsNotAHost_ThrowsOptionsValidationExceptionNamingTheSetting(string domain)'>60</a> | 68 | 1 :heavy_check_mark: | 0 | 7 | 16 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/OptionsValidationTests.cs#L74' title='Task OptionsValidationTests.ValidateOnStart_EveryAuth0SettingValid_DoesNotThrow()'>74</a> | 73 | 1 :heavy_check_mark: | 0 | 7 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/OptionsValidationTests.cs#L29' title='Task OptionsValidationTests.ValidateOnStart_MissingRequiredAuth0Setting_ThrowsOptionsValidationExceptionNamingTheSetting(string key)'>29</a> | 69 | 1 :heavy_check_mark: | 0 | 7 | 16 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/OptionsValidationTests.cs#L43' title='Task OptionsValidationTests.ValidateOnStart_WhitespaceClientSecret_ThrowsOptionsValidationExceptionNamingTheSetting()'>43</a> | 73 | 1 :heavy_check_mark: | 0 | 6 | 13 / 5 |

<a href="#OptionsValidationTests-class-diagram">:link: to `OptionsValidationTests` class diagram</a>

<a href="#ui-tests-integration-components-features-authentication">:top: back to UI.Tests.Integration.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="secretleaktests">
    SecretLeakTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SecretLeakTests` contains 5 members.
- 97 total lines of source code.
- Approximately 33 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/SecretLeakTests.cs#L29' title='UiWebApplicationFactory SecretLeakTests._factory'>29</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/SecretLeakTests.cs#L31' title='SecretLeakTests.SecretLeakTests(UiWebApplicationFactory factory)'>31</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/SecretLeakTests.cs#L39' title='Regex SecretLeakTests.AntiforgeryTokenPattern()'>39</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/SecretLeakTests.cs#L86' title='void SecretLeakTests.Auth0Scheme_SignedIn_KeepsTokensOutOfTheCookie()'>86</a> | 81 | 1 :heavy_check_mark: | 0 | 5 | 13 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Authentication/SecretLeakTests.cs#L42' title='Task SecretLeakTests.VisitorAndUserJourneys_NeverExposeTheClientSecret()'>42</a> | 50 | 4 :heavy_check_mark: | 0 | 20 | 43 / 26 |

<a href="#SecretLeakTests-class-diagram">:link: to `SecretLeakTests` class diagram</a>

<a href="#ui-tests-integration-components-features-authentication">:top: back to UI.Tests.Integration.Components.Features.Authentication</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-integration-fixtures">
    UI.Tests.Integration.Fixtures :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Integration.Fixtures` namespace contains 2 named types.

- 2 named types.
- 128 total lines of source code.
- Approximately 24 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

<details>
<summary>
  <strong id="testauthhandler">
    TestAuthHandler :heavy_check_mark:
  </strong>
</summary>
<br>

- The `TestAuthHandler` contains 5 members.
- 65 total lines of source code.
- Approximately 12 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Fixtures/TestAuthHandler.cs#L49' title='TestAuthHandler.TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)'>49</a> | 95 | 1 :heavy_check_mark: | 0 | 5 | 7 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Fixtures/TestAuthHandler.cs#L55' title='Task<AuthenticateResult> TestAuthHandler.HandleAuthenticateAsync()'>55</a> | 63 | 5 :heavy_check_mark: | 0 | 10 | 32 / 10 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Fixtures/TestAuthHandler.cs#L44' title='string TestAuthHandler.RoleClaimHeaderName'>44</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Fixtures/TestAuthHandler.cs#L33' title='string TestAuthHandler.SchemeName'>33</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Fixtures/TestAuthHandler.cs#L38' title='string TestAuthHandler.UserHeaderName'>38</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#TestAuthHandler-class-diagram">:link: to `TestAuthHandler` class diagram</a>

<a href="#ui-tests-integration-fixtures">:top: back to UI.Tests.Integration.Fixtures</a>

</details>

<details>
<summary>
  <strong id="uiwebapplicationfactory">
    UiWebApplicationFactory :heavy_check_mark:
  </strong>
</summary>
<br>

- The `UiWebApplicationFactory` contains 4 members.
- 57 total lines of source code.
- Approximately 12 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Fixtures/UiWebApplicationFactory.cs#L44' title='void UiWebApplicationFactory.ConfigureWebHost(IWebHostBuilder builder)'>44</a> | 63 | 1 :heavy_check_mark: | 0 | 4 | 33 / 10 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Fixtures/UiWebApplicationFactory.cs#L36' title='string UiWebApplicationFactory.PlaceholderClientId'>36</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Fixtures/UiWebApplicationFactory.cs#L41' title='string UiWebApplicationFactory.PlaceholderClientSecret'>41</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Fixtures/UiWebApplicationFactory.cs#L31' title='string UiWebApplicationFactory.PlaceholderDomain'>31</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#UiWebApplicationFactory-class-diagram">:link: to `UiWebApplicationFactory` class diagram</a>

<a href="#ui-tests-integration-fixtures">:top: back to UI.Tests.Integration.Fixtures</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-integration">
    UI.Tests.Integration :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Integration` namespace contains 3 named types.

- 3 named types.
- 282 total lines of source code.
- Approximately 92 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="apptests">
    AppTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `AppTests` contains 19 members.
- 212 total lines of source code.
- Approximately 74 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L21' title='HttpClient AppTests._client'>21</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L23' title='AppTests.AppTests(UiWebApplicationFactory factory)'>23</a> | 88 | 1 :heavy_check_mark: | 0 | 3 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L37' title='Regex AppTests.BodyTagPattern()'>37</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L119' title='Task AppTests.GetHome_NoCookieBlueOrUnknownPaletteValue_RendersNoDataPaletteAttribute(string? cookieValue)'>119</a> | 69 | 1 :heavy_check_mark: | 0 | 8 | 16 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L102' title='Task AppTests.GetHome_PaletteCookieSetToRose_RendersDataPaletteRoseAttribute()'>102</a> | 77 | 1 :heavy_check_mark: | 0 | 6 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L133' title='Task AppTests.GetHome_ReturnsBodyElementWithAccentBackgroundClasses()'>133</a> | 73 | 1 :heavy_check_mark: | 0 | 8 | 15 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L72' title='Task AppTests.GetHome_ReturnsHtmlElementWithSchemeClassesAndNoDataThemeAttribute()'>72</a> | 70 | 1 :heavy_check_mark: | 0 | 8 | 16 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L149' title='Task AppTests.GetHome_ReturnsMainLayoutDivWithAccentBackgroundClasses()'>149</a> | 70 | 1 :heavy_check_mark: | 0 | 8 | 16 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L57' title='Task AppTests.GetHome_ReturnsOkWithStylesheetLink()'>57</a> | 76 | 1 :heavy_check_mark: | 0 | 7 | 14 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L88' title='Task<string> AppTests.GetHomeHtmlWithPaletteCookieAsync(string? cookieValue)'>88</a> | 72 | 2 :heavy_check_mark: | 0 | 7 | 12 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L182' title='Task AppTests.GetStylesheet_CompilesDarkUtilityUnderDataThemeAttributeAndPrefersColorScheme()'>182</a> | 70 | 1 :heavy_check_mark: | 0 | 8 | 18 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L166' title='Task AppTests.GetStylesheet_ReturnsCssContainingHomeOnlyUtility()'>166</a> | 70 | 2 :heavy_check_mark: | 0 | 7 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L45' title='Task<Uri> AppTests.GetStylesheetUriAsync()'>45</a> | 72 | 1 :heavy_check_mark: | 0 | 7 | 10 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L201' title='Task AppTests.GetUnknownRoute_ReturnsNotFoundWithNotFoundPageText()'>201</a> | 76 | 1 :heavy_check_mark: | 0 | 6 | 14 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L34' title='Regex AppTests.HtmlTagPattern()'>34</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L40' title='Regex AppTests.MainLayoutDivPattern()'>40</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L216' title='Task AppTests.PostUnknownRoute_KeepsStatusWithoutRenderingNotFoundPage()'>216</a> | 76 | 1 :heavy_check_mark: | 0 | 6 | 15 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L31' title='Regex AppTests.StylesheetHrefPattern()'>31</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/AppTests.cs#L43' title='Regex AppTests.WhitespacePattern()'>43</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |

<a href="#AppTests-class-diagram">:link: to `AppTests` class diagram</a>

<a href="#ui-tests-integration">:top: back to UI.Tests.Integration</a>

</details>

<details>
<summary>
  <strong id="healthendpointstests">
    HealthEndpointsTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `HealthEndpointsTests` contains 2 members.
- 38 total lines of source code.
- Approximately 14 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/HealthEndpointsTests.cs#L24' title='Task HealthEndpointsTests.GetHealthEndpoint_DevelopmentEnvironment_ReturnsOk(string path)'>24</a> | 70 | 1 :heavy_check_mark: | 0 | 10 | 17 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/HealthEndpointsTests.cs#L42' title='Task HealthEndpointsTests.GetHealthEndpoint_ProductionEnvironment_ReturnsNotFound(string path)'>42</a> | 70 | 1 :heavy_check_mark: | 0 | 10 | 17 / 7 |

<a href="#HealthEndpointsTests-class-diagram">:link: to `HealthEndpointsTests` class diagram</a>

<a href="#ui-tests-integration">:top: back to UI.Tests.Integration</a>

</details>

<details>
<summary>
  <strong id="timeproviderregistrationtests">
    TimeProviderRegistrationTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `TimeProviderRegistrationTests` contains 3 members.
- 23 total lines of source code.
- Approximately 4 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/TimeProviderRegistrationTests.cs#L18' title='UiWebApplicationFactory TimeProviderRegistrationTests._factory'>18</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/TimeProviderRegistrationTests.cs#L20' title='TimeProviderRegistrationTests.TimeProviderRegistrationTests(UiWebApplicationFactory factory)'>20</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/TimeProviderRegistrationTests.cs#L28' title='void TimeProviderRegistrationTests.Services_TimeProvider_ResolvesToSystemTimeProvider()'>28</a> | 88 | 1 :heavy_check_mark: | 0 | 5 | 11 / 2 |

<a href="#TimeProviderRegistrationTests-class-diagram">:link: to `TimeProviderRegistrationTests` class diagram</a>

<a href="#ui-tests-integration">:top: back to UI.Tests.Integration</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-integration-components-layout">
    UI.Tests.Integration.Components.Layout :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Integration.Components.Layout` namespace contains 1 named types.

- 1 named types.
- 30 total lines of source code.
- Approximately 6 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

<details>
<summary>
  <strong id="buildinforegistrationtests">
    BuildInfoRegistrationTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `BuildInfoRegistrationTests` contains 3 members.
- 27 total lines of source code.
- Approximately 6 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Layout/BuildInfoRegistrationTests.cs#L19' title='UiWebApplicationFactory BuildInfoRegistrationTests._factory'>19</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Layout/BuildInfoRegistrationTests.cs#L21' title='BuildInfoRegistrationTests.BuildInfoRegistrationTests(UiWebApplicationFactory factory)'>21</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Layout/BuildInfoRegistrationTests.cs#L31' title='void BuildInfoRegistrationTests.Services_BuildInfo_ResolvesAsSingleton()'>31</a> | 78 | 1 :heavy_check_mark: | 0 | 5 | 15 / 4 |

<a href="#BuildInfoRegistrationTests-class-diagram">:link: to `BuildInfoRegistrationTests` class diagram</a>

<a href="#ui-tests-integration-components-layout">:top: back to UI.Tests.Integration.Components.Layout</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-integration-components-features-palettes">
    UI.Tests.Integration.Components.Features.Palettes :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Integration.Components.Features.Palettes` namespace contains 1 named types.

- 1 named types.
- 164 total lines of source code.
- Approximately 51 lines of executable code.
- The highest cyclomatic complexity is 6 :heavy_check_mark:.

<details>
<summary>
  <strong id="paletteendpointtests">
    PaletteEndpointTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `PaletteEndpointTests` contains 12 members.
- 161 total lines of source code.
- Approximately 51 lines of executable code.
- The highest cyclomatic complexity is 6 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Palettes/PaletteEndpointTests.cs#L26' title='UiWebApplicationFactory PaletteEndpointTests._factory'>26</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Palettes/PaletteEndpointTests.cs#L28' title='PaletteEndpointTests.PaletteEndpointTests(UiWebApplicationFactory factory)'>28</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Palettes/PaletteEndpointTests.cs#L36' title='Regex PaletteEndpointTests.AntiforgeryInputPattern()'>36</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Palettes/PaletteEndpointTests.cs#L42' title='Task PaletteEndpointTests.GetPalette_ReturnsMethodNotAllowed()'>42</a> | 78 | 1 :heavy_check_mark: | 0 | 7 | 14 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Palettes/PaletteEndpointTests.cs#L120' title='Task PaletteEndpointTests.PostPalette_UnknownValue_ReturnsProblemDetailsWithPaletteUnknownCode()'>120</a> | 64 | 2 :heavy_check_mark: | 0 | 14 | 22 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Palettes/PaletteEndpointTests.cs#L79' title='Task PaletteEndpointTests.PostPalette_ValidTokenAndBlue_SetsBlueCookie()'>79</a> | 69 | 1 :heavy_check_mark: | 0 | 13 | 19 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Palettes/PaletteEndpointTests.cs#L99' title='Task PaletteEndpointTests.PostPalette_ValidTokenAndNonLocalReturnUrl_RedirectsToRoot()'>99</a> | 69 | 1 :heavy_check_mark: | 0 | 13 | 20 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Palettes/PaletteEndpointTests.cs#L57' title='Task PaletteEndpointTests.PostPalette_ValidTokenAndRose_SetsRoseCookieWithSpecAttributesAndRedirectsToReturnUrl()'>57</a> | 67 | 1 :heavy_check_mark: | 0 | 13 | 21 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Palettes/PaletteEndpointTests.cs#L143' title='Task PaletteEndpointTests.PostPalette_WithoutValidAntiforgeryToken_RedirectsToRootWithoutSettingCookie()'>143</a> | 70 | 1 :heavy_check_mark: | 0 | 11 | 18 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Palettes/PaletteEndpointTests.cs#L174' title='Task<string> PaletteEndpointTests.ScrapeAntiforgeryTokenAsync(HttpClient client)'>174</a> | 72 | 1 :heavy_check_mark: | 0 | 7 | 12 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Palettes/PaletteEndpointTests.cs#L161' title='void PaletteEndpointTests.ShouldSetPaletteCookieMatchingSpec(HttpResponseMessage response, string expectedValue)'>161</a> | 80 | 6 :heavy_check_mark: | 0 | 2 | 10 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Palettes/PaletteEndpointTests.cs#L39' title='Regex PaletteEndpointTests.ValueAttributePattern()'>39</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |

<a href="#PaletteEndpointTests-class-diagram">:link: to `PaletteEndpointTests` class diagram</a>

<a href="#ui-tests-integration-components-features-palettes">:top: back to UI.Tests.Integration.Components.Features.Palettes</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-integration-components-features-profile">
    UI.Tests.Integration.Components.Features.Profile :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Integration.Components.Features.Profile` namespace contains 2 named types.

- 2 named types.
- 134 total lines of source code.
- Approximately 46 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="profilenavlinktests">
    ProfileNavLinkTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ProfileNavLinkTests` contains 5 members.
- 55 total lines of source code.
- Approximately 17 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Profile/ProfileNavLinkTests.cs#L18' title='UiWebApplicationFactory ProfileNavLinkTests._factory'>18</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Profile/ProfileNavLinkTests.cs#L20' title='ProfileNavLinkTests.ProfileNavLinkTests(UiWebApplicationFactory factory)'>20</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Profile/ProfileNavLinkTests.cs#L28' title='Task ProfileNavLinkTests.GetHome_User_ShowsProfileLink()'>28</a> | 66 | 1 :heavy_check_mark: | 0 | 8 | 18 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Profile/ProfileNavLinkTests.cs#L47' title='Task ProfileNavLinkTests.GetHome_Visitor_HidesProfileLink()'>47</a> | 73 | 1 :heavy_check_mark: | 0 | 7 | 15 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Profile/ProfileNavLinkTests.cs#L64' title='string ProfileNavLinkTests.NavMarkup(string html)'>64</a> | 83 | 2 :heavy_check_mark: | 0 | 5 | 8 / 2 |

<a href="#ProfileNavLinkTests-class-diagram">:link: to `ProfileNavLinkTests` class diagram</a>

<a href="#ui-tests-integration-components-features-profile">:top: back to UI.Tests.Integration.Components.Features.Profile</a>

</details>

<details>
<summary>
  <strong id="profilepagetests">
    ProfilePageTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ProfilePageTests` contains 5 members.
- 73 total lines of source code.
- Approximately 29 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Profile/ProfilePageTests.cs#L24' title='UiWebApplicationFactory ProfilePageTests._factory'>24</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Profile/ProfilePageTests.cs#L26' title='ProfilePageTests.ProfilePageTests(UiWebApplicationFactory factory)'>26</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Profile/ProfilePageTests.cs#L77' title='Task ProfilePageTests.GetProfile_ClaimValueContainsMarkup_RendersItAsEscapedText()'>77</a> | 67 | 1 :heavy_check_mark: | 0 | 8 | 18 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Profile/ProfilePageTests.cs#L56' title='Task ProfilePageTests.GetProfile_User_ReturnsOkShowingOwnClaimTypeAndValue()'>56</a> | 64 | 1 :heavy_check_mark: | 0 | 8 | 20 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Profile/ProfilePageTests.cs#L34' title='Task ProfilePageTests.GetProfile_Visitor_IsChallengedBackToProfile()'>34</a> | 65 | 1 :heavy_check_mark: | 0 | 13 | 21 / 9 |

<a href="#ProfilePageTests-class-diagram">:link: to `ProfilePageTests` class diagram</a>

<a href="#ui-tests-integration-components-features-profile">:top: back to UI.Tests.Integration.Components.Features.Profile</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-integration-components-features-themes">
    UI.Tests.Integration.Components.Features.Themes :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Integration.Components.Features.Themes` namespace contains 2 named types.

- 2 named types.
- 265 total lines of source code.
- Approximately 99 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="themeendpointtests">
    ThemeEndpointTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ThemeEndpointTests` contains 15 members.
- 204 total lines of source code.
- Approximately 77 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeEndpointTests.cs#L26' title='UiWebApplicationFactory ThemeEndpointTests._factory'>26</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeEndpointTests.cs#L28' title='ThemeEndpointTests.ThemeEndpointTests(UiWebApplicationFactory factory)'>28</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeEndpointTests.cs#L36' title='Regex ThemeEndpointTests.AntiforgeryInputPattern()'>36</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeEndpointTests.cs#L187' title='HttpClient ThemeEndpointTests.CreateNonRedirectingClient()'>187</a> | 79 | 1 :heavy_check_mark: | 0 | 5 | 7 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeEndpointTests.cs#L42' title='Task ThemeEndpointTests.GetTheme_ReturnsMethodNotAllowedWithAllowPost()'>42</a> | 78 | 1 :heavy_check_mark: | 0 | 7 | 14 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeEndpointTests.cs#L136' title='Task ThemeEndpointTests.PostTheme_InvalidAntiforgeryToken_RedirectsToReturnUrlWithoutSettingCookie()'>136</a> | 70 | 1 :heavy_check_mark: | 0 | 7 | 17 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeEndpointTests.cs#L121' title='Task ThemeEndpointTests.PostTheme_MissingAntiforgeryToken_RedirectsToReturnUrlWithoutSettingCookie()'>121</a> | 72 | 1 :heavy_check_mark: | 0 | 8 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeEndpointTests.cs#L156' title='Task ThemeEndpointTests.PostTheme_NoFormContent_RedirectsToRootWithoutSettingCookie(string? mediaType)'>156</a> | 67 | 2 :heavy_check_mark: | 0 | 10 | 18 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeEndpointTests.cs#L173' title='Task ThemeEndpointTests.PostTheme_NonLocalReturnUrl_RedirectsToRoot()'>173</a> | 72 | 1 :heavy_check_mark: | 0 | 7 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeEndpointTests.cs#L84' title='Task ThemeEndpointTests.PostTheme_System_DeletesCookieAndRedirectsToReturnUrl()'>84</a> | 67 | 2 :heavy_check_mark: | 0 | 7 | 17 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeEndpointTests.cs#L102' title='Task ThemeEndpointTests.PostTheme_UnknownValue_ReturnsProblemDetailsWithThemeUnknownCodeAndSetsNoCookie()'>102</a> | 64 | 2 :heavy_check_mark: | 0 | 7 | 18 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeEndpointTests.cs#L59' title='Task ThemeEndpointTests.PostTheme_ValidTokenKnownValue_SetsCookieWithExpectedAttributesAndRedirectsToReturnUrl(string theme)'>59</a> | 59 | 1 :heavy_check_mark: | 0 | 8 | 26 / 14 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeEndpointTests.cs#L195' title='Task<HttpResponseMessage> ThemeEndpointTests.PostThemeAsync(HttpClient client, string? token, string theme, string returnUrl)'>195</a> | 72 | 2 :heavy_check_mark: | 0 | 9 | 19 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeEndpointTests.cs#L217' title='Task<string> ThemeEndpointTests.ScrapeAntiforgeryTokenAsync(HttpClient client)'>217</a> | 72 | 1 :heavy_check_mark: | 0 | 7 | 12 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeEndpointTests.cs#L39' title='Regex ThemeEndpointTests.ValueAttributePattern()'>39</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |

<a href="#ThemeEndpointTests-class-diagram">:link: to `ThemeEndpointTests` class diagram</a>

<a href="#ui-tests-integration-components-features-themes">:top: back to UI.Tests.Integration.Components.Features.Themes</a>

</details>

<details>
<summary>
  <strong id="themerenderingtests">
    ThemeRenderingTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ThemeRenderingTests` contains 5 members.
- 55 total lines of source code.
- Approximately 22 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeRenderingTests.cs#L20' title='UiWebApplicationFactory ThemeRenderingTests._factory'>20</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeRenderingTests.cs#L22' title='ThemeRenderingTests.ThemeRenderingTests(UiWebApplicationFactory factory)'>22</a> | 88 | 1 :heavy_check_mark: | 0 | 2 | 6 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeRenderingTests.cs#L35' title='Task ThemeRenderingTests.GetHome_ThemeCookieLightOrDark_RendersMatchingDataThemeAttribute(string cookieValue, string expectedAttribute)'>35</a> | 65 | 1 :heavy_check_mark: | 0 | 10 | 20 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeRenderingTests.cs#L56' title='Task ThemeRenderingTests.GetHome_ThemeCookieSystemOrUnknown_RendersNoDataThemeAttribute(string cookieValue)'>56</a> | 65 | 1 :heavy_check_mark: | 0 | 10 | 19 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Integration/Components/Features/Themes/ThemeRenderingTests.cs#L30' title='Regex ThemeRenderingTests.HtmlTagPattern()'>30</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |

<a href="#ThemeRenderingTests-class-diagram">:link: to `ThemeRenderingTests` class diagram</a>

<a href="#ui-tests-integration-components-features-themes">:top: back to UI.Tests.Integration.Components.Features.Themes</a>

</details>

</details>

<a href="#ui-tests-integration">:top: back to UI.Tests.Integration</a>

<div id='ui-tests-unit'></div>

## UI.Tests.Unit :heavy_check_mark:

The *UI.Tests.Unit.csproj* project file contains:

- 12 namespaces.
- 35 named types.
- 3,586 total lines of source code.
- Approximately 1,191 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

<details>
<summary>
  <strong id="ui-tests-unit-components-features-admin">
    UI.Tests.Unit.Components.Features.Admin :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Unit.Components.Features.Admin` namespace contains 1 named types.

- 1 named types.
- 52 total lines of source code.
- Approximately 18 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

<details>
<summary>
  <strong id="adminpagetests">
    AdminPageTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `AdminPageTests` contains 3 members.
- 49 total lines of source code.
- Approximately 18 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Admin/AdminPageTests.cs#L23' title='void AdminPageTests.Render_Admin_ShowsAdminEyebrowAdminTitleAndLead()'>23</a> | 74 | 1 :heavy_check_mark: | 0 | 4 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Admin/AdminPageTests.cs#L38' title='void AdminPageTests.Render_Admin_ShowsProtectionStatTilesReadFromApplicationConstants()'>38</a> | 67 | 1 :heavy_check_mark: | 0 | 6 | 16 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Admin/AdminPageTests.cs#L55' title='void AdminPageTests.Render_Admin_WithRoleClaims_ShowsOneAccentBadgePerRoleClaim()'>55</a> | 74 | 1 :heavy_check_mark: | 0 | 7 | 14 / 5 |

<a href="#AdminPageTests-class-diagram">:link: to `AdminPageTests` class diagram</a>

<a href="#ui-tests-unit-components-features-admin">:top: back to UI.Tests.Unit.Components.Features.Admin</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-unit-components-features-authentication">
    UI.Tests.Unit.Components.Features.Authentication :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Unit.Components.Features.Authentication` namespace contains 5 named types.

- 5 named types.
- 514 total lines of source code.
- Approximately 149 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="accessdeniedpagetests">
    AccessDeniedPageTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `AccessDeniedPageTests` contains 5 members.
- 74 total lines of source code.
- Approximately 24 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/AccessDeniedPageTests.cs#L80' title='void AccessDeniedPageTests.OnInitialized_CascadedHttpContext_SetsStatusCodeToForbidden()'>80</a> | 82 | 1 :heavy_check_mark: | 0 | 3 | 12 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/AccessDeniedPageTests.cs#L21' title='void AccessDeniedPageTests.Render_ShowsAccessDeniedHeading()'>21</a> | 77 | 1 :heavy_check_mark: | 0 | 5 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/AccessDeniedPageTests.cs#L64' title='void AccessDeniedPageTests.Render_ShowsBackToHomeLink()'>64</a> | 71 | 1 :heavy_check_mark: | 0 | 6 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/AccessDeniedPageTests.cs#L49' title='void AccessDeniedPageTests.Render_ShowsLead()'>49</a> | 74 | 1 :heavy_check_mark: | 0 | 5 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/AccessDeniedPageTests.cs#L35' title='void AccessDeniedPageTests.Render_ShowsStatusCodeEyebrow()'>35</a> | 74 | 1 :heavy_check_mark: | 0 | 5 | 13 / 5 |

<a href="#AccessDeniedPageTests-class-diagram">:link: to `AccessDeniedPageTests` class diagram</a>

<a href="#ui-tests-unit-components-features-authentication">:top: back to UI.Tests.Unit.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="logindisplaytests-fakeantiforgerystateprovider">
    LoginDisplayTests.FakeAntiforgeryStateProvider :heavy_check_mark:
  </strong>
</summary>
<br>

- The `LoginDisplayTests.FakeAntiforgeryStateProvider` contains 1 members.
- 5 total lines of source code.
- Approximately 1 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/LoginDisplayTests.cs#L238' title='AntiforgeryRequestToken? FakeAntiforgeryStateProvider.GetAntiforgeryToken()'>238</a> | 98 | 1 :heavy_check_mark: | 0 | 3 | 2 / 1 |

<a href="#LoginDisplayTests.FakeAntiforgeryStateProvider-class-diagram">:link: to `LoginDisplayTests.FakeAntiforgeryStateProvider` class diagram</a>

<a href="#ui-tests-unit-components-features-authentication">:top: back to UI.Tests.Unit.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="greetingnametests">
    GreetingNameTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `GreetingNameTests` contains 6 members.
- 84 total lines of source code.
- Approximately 25 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/GreetingNameTests.cs#L95' title='ClaimsPrincipal GreetingNameTests.CreateUser(params (string Type, string? Value)[] claims)'>95</a> | 81 | 1 :heavy_check_mark: | 0 | 6 | 5 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/GreetingNameTests.cs#L41' title='void GreetingNameTests.For_EmailMappedToClaimTypesEmail_ReturnsEmail()'>41</a> | 81 | 1 :heavy_check_mark: | 0 | 5 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/GreetingNameTests.cs#L82' title='void GreetingNameTests.For_NameContainsHtml_ReturnsItUnchanged()'>82</a> | 81 | 1 :heavy_check_mark: | 0 | 5 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/GreetingNameTests.cs#L24' title='void GreetingNameTests.For_User_ReturnsFirstNonEmptyOfNameNicknameAndEmail(string? name, string? nickname, string? email, string expected)'>24</a> | 66 | 1 :heavy_check_mark: | 0 | 6 | 21 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/GreetingNameTests.cs#L56' title='void GreetingNameTests.For_UserWithoutAnyGreetingClaim_ReturnsNull(string? name)'>56</a> | 74 | 1 :heavy_check_mark: | 0 | 6 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/GreetingNameTests.cs#L69' title='void GreetingNameTests.For_Visitor_ReturnsNull()'>69</a> | 82 | 1 :heavy_check_mark: | 0 | 6 | 12 / 3 |

<a href="#GreetingNameTests-class-diagram">:link: to `GreetingNameTests` class diagram</a>

<a href="#ui-tests-unit-components-features-authentication">:top: back to UI.Tests.Unit.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="logindisplaytests">
    LoginDisplayTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `LoginDisplayTests` contains 14 members.
- 218 total lines of source code.
- Approximately 67 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/LoginDisplayTests.cs#L26' title='LoginDisplayTests.LoginDisplayTests()'>26</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/LoginDisplayTests.cs#L143' title='void LoginDisplayTests.Render_User_EmptyOrWhitespaceClaims_AreSkipped(string name, string nickname, string email, string expectedName)'>143</a> | 69 | 1 :heavy_check_mark: | 0 | 6 | 17 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/LoginDisplayTests.cs#L191' title='void LoginDisplayTests.Render_User_LongName_TruncatesTheGreetingAndKeepsTheFullNameInItsTitle()'>191</a> | 70 | 1 :heavy_check_mark: | 0 | 6 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/LoginDisplayTests.cs#L207' title='void LoginDisplayTests.Render_User_NameClaimContainsHtml_ShowsNameEscaped()'>207</a> | 77 | 1 :heavy_check_mark: | 0 | 5 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/LoginDisplayTests.cs#L223' title='void LoginDisplayTests.Render_User_NameClaimSet_IsolatesTheNamesTextDirection(string name)'>223</a> | 74 | 1 :heavy_check_mark: | 0 | 6 | 15 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/LoginDisplayTests.cs#L98' title='void LoginDisplayTests.Render_User_NameClaimSet_ShowsWelcomeWithNameBeforeLogOut()'>98</a> | 75 | 1 :heavy_check_mark: | 0 | 5 | 15 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/LoginDisplayTests.cs#L173' title='void LoginDisplayTests.Render_User_NoUsableGreetingClaim_ShowsLogOutWithoutWelcome(string? name)'>173</a> | 68 | 2 :heavy_check_mark: | 0 | 8 | 19 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/LoginDisplayTests.cs#L127' title='void LoginDisplayTests.Render_User_OnlyEmailClaimSet_ShowsWelcomeWithEmail()'>127</a> | 80 | 1 :heavy_check_mark: | 0 | 5 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/LoginDisplayTests.cs#L114' title='void LoginDisplayTests.Render_User_OnlyNicknameClaimSet_ShowsWelcomeWithNickname()'>114</a> | 80 | 1 :heavy_check_mark: | 0 | 5 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/LoginDisplayTests.cs#L64' title='void LoginDisplayTests.Render_User_ShowsLogOutFormAndNoLogInLink()'>64</a> | 67 | 1 :heavy_check_mark: | 0 | 5 | 17 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/LoginDisplayTests.cs#L49' title='void LoginDisplayTests.Render_Visitor_LogInPillHoverBorderStandsOutFromItsResting()'>49</a> | 80 | 1 :heavy_check_mark: | 0 | 4 | 14 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/LoginDisplayTests.cs#L32' title='void LoginDisplayTests.Render_Visitor_ShowsLogInLinkWithReturnUrlAndDisabledEnhancedNav()'>32</a> | 69 | 1 :heavy_check_mark: | 0 | 5 | 16 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/LoginDisplayTests.cs#L158' title='void LoginDisplayTests.Render_Visitor_ShowsNoWelcomeText()'>158</a> | 85 | 1 :heavy_check_mark: | 0 | 4 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/LoginDisplayTests.cs#L84' title='void LoginDisplayTests.Render_VisitorOnPage_LogInLinkReturnsToTheRightPage(string relativeUri, string expectedReturnUrl)'>84</a> | 72 | 1 :heavy_check_mark: | 0 | 5 | 15 / 6 |

<a href="#LoginDisplayTests-class-diagram">:link: to `LoginDisplayTests` class diagram</a>

<a href="#ui-tests-unit-components-features-authentication">:top: back to UI.Tests.Unit.Components.Features.Authentication</a>

</details>

<details>
<summary>
  <strong id="roleclaimstransformationtests">
    RoleClaimsTransformationTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `RoleClaimsTransformationTests` contains 10 members.
- 126 total lines of source code.
- Approximately 32 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/RoleClaimsTransformationTests.cs#L22' title='RoleClaimsTransformation RoleClaimsTransformationTests._sut'>22</a> | 93 | 0 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/RoleClaimsTransformationTests.cs#L143' title='ClaimsPrincipal RoleClaimsTransformationTests.CreateAuthenticatedPrincipal(params Claim[] claims)'>143</a> | 98 | 1 :heavy_check_mark: | 0 | 4 | 2 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/RoleClaimsTransformationTests.cs#L56' title='Task RoleClaimsTransformationTests.TransformAsync_BracketedValueThatIsNotJson_TakesTheValueAsTheRole()'>56</a> | 75 | 1 :heavy_check_mark: | 0 | 6 | 14 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/RoleClaimsTransformationTests.cs#L98' title='Task RoleClaimsTransformationTests.TransformAsync_CalledTwice_DoesNotDuplicateRoles()'>98</a> | 75 | 1 :heavy_check_mark: | 0 | 6 | 14 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/RoleClaimsTransformationTests.cs#L113' title='Task RoleClaimsTransformationTests.TransformAsync_CustomRoleClaimType_IsHonouredAndDefaultTypeClaimsAreIgnored()'>113</a> | 72 | 1 :heavy_check_mark: | 0 | 7 | 17 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/RoleClaimsTransformationTests.cs#L71' title='Task RoleClaimsTransformationTests.TransformAsync_NoRoleClaim_GrantsNoAdminRole()'>71</a> | 80 | 1 :heavy_check_mark: | 0 | 5 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/RoleClaimsTransformationTests.cs#L84' title='Task RoleClaimsTransformationTests.TransformAsync_OnlyUserRoleClaim_GrantsNoAdminRole()'>84</a> | 79 | 1 :heavy_check_mark: | 0 | 6 | 13 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/RoleClaimsTransformationTests.cs#L27' title='Task RoleClaimsTransformationTests.TransformAsync_RoleClaimHoldsAdmin_AddsAdminRole(string roleClaimValue)'>27</a> | 73 | 1 :heavy_check_mark: | 0 | 7 | 15 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/RoleClaimsTransformationTests.cs#L41' title='Task RoleClaimsTransformationTests.TransformAsync_TwoSeparateRoleClaims_AddsAdminRole()'>41</a> | 79 | 1 :heavy_check_mark: | 0 | 6 | 14 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Authentication/RoleClaimsTransformationTests.cs#L131' title='Task RoleClaimsTransformationTests.TransformAsync_UnauthenticatedPrincipal_GainsNoRoles()'>131</a> | 81 | 1 :heavy_check_mark: | 0 | 6 | 12 / 3 |

<a href="#RoleClaimsTransformationTests-class-diagram">:link: to `RoleClaimsTransformationTests` class diagram</a>

<a href="#ui-tests-unit-components-features-authentication">:top: back to UI.Tests.Unit.Components.Features.Authentication</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-unit-components-features-home">
    UI.Tests.Unit.Components.Features.Home :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Unit.Components.Features.Home` namespace contains 1 named types.

- 1 named types.
- 149 total lines of source code.
- Approximately 64 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

<details>
<summary>
  <strong id="homepagetests">
    HomePageTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `HomePageTests` contains 9 members.
- 146 total lines of source code.
- Approximately 64 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Home/HomePageTests.cs#L157' title='IElement HomePageTests.CardWithHeading(IRenderedComponent<HomePage> cut, string heading)'>157</a> | 78 | 2 :heavy_check_mark: | 0 | 6 | 6 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Home/HomePageTests.cs#L143' title='void HomePageTests.Render_HighlightsCard_ShowsEachBadgeWithTheSpecsTone(string label, string expectedToneClass)'>143</a> | 62 | 1 :heavy_check_mark: | 0 | 6 | 20 / 12 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Home/HomePageTests.cs#L21' title='void HomePageTests.Render_ShowsAppNameHeadingUnderTemplateEyebrowWithTheSpecsLead()'>21</a> | 65 | 4 :heavy_check_mark: | 0 | 8 | 19 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Home/HomePageTests.cs#L71' title='void HomePageTests.Render_ShowsSecondaryViewOnGitHubLinkToTheRepository()'>71</a> | 78 | 1 :heavy_check_mark: | 0 | 5 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Home/HomePageTests.cs#L85' title='void HomePageTests.Render_ShowsStatTilesForStackUiAndAuth()'>85</a> | 65 | 1 :heavy_check_mark: | 0 | 7 | 16 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Home/HomePageTests.cs#L56' title='void HomePageTests.Render_User_ShowsPrimaryYourProfileLinkToProfileWithEnhancedNavDisabled()'>56</a> | 74 | 1 :heavy_check_mark: | 0 | 5 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Home/HomePageTests.cs#L41' title='void HomePageTests.Render_Visitor_ShowsPrimaryLogInLinkToProfileWithEnhancedNavDisabled()'>41</a> | 74 | 1 :heavy_check_mark: | 0 | 5 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Home/HomePageTests.cs#L122' title='void HomePageTests.Render_WhatsInsideCard_CarriesANeutralTemplateBadge()'>122</a> | 71 | 1 :heavy_check_mark: | 0 | 5 | 14 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Home/HomePageTests.cs#L107' title='void HomePageTests.Render_WhatsInsideCard_ListsEachProjectWithTheSpecsText(string expectedItemText)'>107</a> | 64 | 1 :heavy_check_mark: | 0 | 8 | 19 / 11 |

<a href="#HomePageTests-class-diagram">:link: to `HomePageTests` class diagram</a>

<a href="#ui-tests-unit-components-features-home">:top: back to UI.Tests.Unit.Components.Features.Home</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-unit-components-layout">
    UI.Tests.Unit.Components.Layout :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Unit.Components.Layout` namespace contains 7 named types.

- 7 named types.
- 826 total lines of source code.
- Approximately 280 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="commitlabeltests">
    CommitLabelTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `CommitLabelTests` contains 4 members.
- 58 total lines of source code.
- Approximately 18 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/CommitLabelTests.cs#L16' title='string CommitLabelTests.Commit'>16</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/CommitLabelTests.cs#L59' title='void CommitLabelTests.FromCommit_EmptyOrShortCommit_ReturnsCommitAsIs(string commit, string expectedText, string expectedLink)'>59</a> | 73 | 1 :heavy_check_mark: | 0 | 4 | 17 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/CommitLabelTests.cs#L24' title='void CommitLabelTests.FromCommit_HttpsRepositoryUrl_ReturnsShortShaLinkingToFullSha(string repositoryUrl)'>24</a> | 72 | 1 :heavy_check_mark: | 0 | 4 | 17 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/CommitLabelTests.cs#L42' title='void CommitLabelTests.FromCommit_NoOrNonHttpsRepositoryUrl_ReturnsShortShaWithNoLink(string repositoryUrl)'>42</a> | 72 | 1 :heavy_check_mark: | 0 | 4 | 17 / 6 |

<a href="#CommitLabelTests-class-diagram">:link: to `CommitLabelTests` class diagram</a>

<a href="#ui-tests-unit-components-layout">:top: back to UI.Tests.Unit.Components.Layout</a>

</details>

<details>
<summary>
  <strong id="footertests-fixedtimeprovider">
    FooterTests.FixedTimeProvider :question:
  </strong>
</summary>
<br>

- The `FooterTests.FixedTimeProvider` contains 0 members.
- 1 total lines of source code.
- Approximately 0 lines of executable code.
- The highest cyclomatic complexity is 0 :question:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |

<a href="#FooterTests.FixedTimeProvider-class-diagram">:link: to `FooterTests.FixedTimeProvider` class diagram</a>

<a href="#ui-tests-unit-components-layout">:top: back to UI.Tests.Unit.Components.Layout</a>

</details>

<details>
<summary>
  <strong id="footertests">
    FooterTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `FooterTests` contains 11 members.
- 157 total lines of source code.
- Approximately 62 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/FooterTests.cs#L24' title='string FooterTests.Commit'>24</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/FooterTests.cs#L175' title='DateTimeOffset FooterTests.GetUtcNow()'>175</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/FooterTests.cs#L101' title='void FooterTests.Render_CommitEmpty_HidesLastCommitItem()'>101</a> | 70 | 2 :heavy_check_mark: | 0 | 7 | 17 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/FooterTests.cs#L82' title='void FooterTests.Render_CommitKnown_ShowsFirstSevenCharactersLinkingToFullSha()'>82</a> | 65 | 1 :heavy_check_mark: | 0 | 10 | 17 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/FooterTests.cs#L138' title='void FooterTests.Render_NonHttpsRepositoryUrl_RendersValuesWithNoLinks(string repositoryUrl)'>138</a> | 71 | 1 :heavy_check_mark: | 0 | 8 | 16 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/FooterTests.cs#L119' title='void FooterTests.Render_NoRepositoryUrl_RendersValuesWithNoLinks()'>119</a> | 70 | 1 :heavy_check_mark: | 0 | 9 | 17 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/FooterTests.cs#L63' title='void FooterTests.Render_ReleaseValue_ShowsReleaseLabelLinkingToExpectedUrl(string release, string expectedText, string expectedLink)'>63</a> | 62 | 1 :heavy_check_mark: | 0 | 9 | 21 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/FooterTests.cs#L156' title='void FooterTests.Render_RepositoryUrlWithTrailingGitOrSlash_ProducesLinksWithoutThem(string repositoryUrl)'>156</a> | 61 | 1 :heavy_check_mark: | 0 | 11 | 21 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/FooterTests.cs#L27' title='void FooterTests.Render_ShowsAppName()'>27</a> | 74 | 1 :heavy_check_mark: | 0 | 8 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/FooterTests.cs#L44' title='void FooterTests.Render_ShowsCopyrightWithYearFromInjectedTimeProvider(int year)'>44</a> | 69 | 1 :heavy_check_mark: | 0 | 9 | 16 / 7 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/FooterTests.cs#L22' title='string FooterTests.RepositoryUrl'>22</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#FooterTests-class-diagram">:link: to `FooterTests` class diagram</a>

<a href="#ui-tests-unit-components-layout">:top: back to UI.Tests.Unit.Components.Layout</a>

</details>

<details>
<summary>
  <strong id="mainlayouttests">
    MainLayoutTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `MainLayoutTests` contains 7 members.
- 94 total lines of source code.
- Approximately 35 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/MainLayoutTests.cs#L22' title='MainLayoutTests.MainLayoutTests()'>22</a> | 89 | 1 :heavy_check_mark: | 0 | 2 | 6 / 3 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/MainLayoutTests.cs#L20' title='string MainLayoutTests.BodyMarkup'>20</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/MainLayoutTests.cs#L96' title='void MainLayoutTests.Render_ErrorUi_InnerRowHoldsMessageReloadLinkAndDismissButton()'>96</a> | 69 | 1 :heavy_check_mark: | 0 | 5 | 16 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/MainLayoutTests.cs#L74' title='void MainLayoutTests.Render_ErrorUi_KeepsDataNosnippetAndCarriesSpecAmberRootClassesWithNoFlexClass()'>74</a> | 66 | 1 :heavy_check_mark: | 0 | 5 | 21 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/MainLayoutTests.cs#L60' title='void MainLayoutTests.Render_ErrorUiStartsHidden()'>60</a> | 74 | 1 :heavy_check_mark: | 0 | 5 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/MainLayoutTests.cs#L43' title='void MainLayoutTests.Render_IncludesNavMenuLinkToHome()'>43</a> | 67 | 1 :heavy_check_mark: | 0 | 6 | 16 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/MainLayoutTests.cs#L30' title='void MainLayoutTests.Render_RendersBodyContent()'>30</a> | 78 | 1 :heavy_check_mark: | 0 | 4 | 12 / 4 |

<a href="#MainLayoutTests-class-diagram">:link: to `MainLayoutTests` class diagram</a>

<a href="#ui-tests-unit-components-layout">:top: back to UI.Tests.Unit.Components.Layout</a>

</details>

<details>
<summary>
  <strong id="navmenutests">
    NavMenuTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `NavMenuTests` contains 16 members.
- 214 total lines of source code.
- Approximately 81 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L221' title='void NavMenuTests.AssertLink(IElement container, string text, string expectedHref)'>221</a> | 79 | 1 :heavy_check_mark: | 0 | 2 | 5 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L227' title='void NavMenuTests.AssertLinkAbsent(IElement container, string text)'>227</a> | 86 | 1 :heavy_check_mark: | 0 | 2 | 4 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L24' title='string NavMenuTests.MobileMenuSelector'>24</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L26' title='string NavMenuTests.PaletteFormSelector'>26</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L96' title='void NavMenuTests.Render_Admin_MenuAddsAdminBaseRelative(string menuSelector)'>96</a> | 67 | 1 :heavy_check_mark: | 0 | 6 | 17 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L29' title='void NavMenuTests.Render_BrandLink_IsBaseRelativeAndShowsAriaHiddenLetterTileBeforeAppName()'>29</a> | 60 | 2 :heavy_check_mark: | 0 | 8 | 28 / 13 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L112' title='void NavMenuTests.Render_DesktopNav_CarriesHiddenAndMdFlexClasses()'>112</a> | 77 | 1 :heavy_check_mark: | 0 | 5 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L188' title='void NavMenuTests.Render_DesktopNav_RendersPaletteMenuAfterThemeControl()'>188</a> | 68 | 1 :heavy_check_mark: | 0 | 7 | 16 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L156' title='void NavMenuTests.Render_DesktopNav_RendersThemeControlNotInMobileLayout()'>156</a> | 74 | 1 :heavy_check_mark: | 0 | 5 | 16 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L126' title='void NavMenuTests.Render_MobileMenu_DetailsCarriesMdHiddenClass()'>126</a> | 78 | 1 :heavy_check_mark: | 0 | 5 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L205' title='void NavMenuTests.Render_MobileMenu_RendersPaletteMenuAfterThemeControl()'>205</a> | 68 | 1 :heavy_check_mark: | 0 | 7 | 16 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L173' title='void NavMenuTests.Render_MobileMenu_RendersThemeControlInMobileLayout()'>173</a> | 74 | 1 :heavy_check_mark: | 0 | 5 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L140' title='void NavMenuTests.Render_OnHomePage_HomeLinkInDesktopNavIsActiveWithAccentClasses()'>140</a> | 73 | 1 :heavy_check_mark: | 0 | 5 | 15 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L78' title='void NavMenuTests.Render_User_MenuAddsProfileBaseRelativeButNotAdmin(string menuSelector)'>78</a> | 67 | 1 :heavy_check_mark: | 0 | 6 | 17 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L60' title='void NavMenuTests.Render_Visitor_MenuListsOnlyHomeBaseRelative(string menuSelector)'>60</a> | 68 | 1 :heavy_check_mark: | 0 | 6 | 17 / 8 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/NavMenuTests.cs#L20' title='string NavMenuTests.ThemeFormSelector'>20</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#NavMenuTests-class-diagram">:link: to `NavMenuTests` class diagram</a>

<a href="#ui-tests-unit-components-layout">:top: back to UI.Tests.Unit.Components.Layout</a>

</details>

<details>
<summary>
  <strong id="reconnectmodaltests">
    ReconnectModalTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ReconnectModalTests` contains 13 members.
- 204 total lines of source code.
- Approximately 62 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReconnectModalTests.cs#L20' title='string[] ReconnectModalTests.CardSectionClasses'>20</a> | 84 | 0 :heavy_check_mark: | 0 | 1 | 10 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReconnectModalTests.cs#L33' title='string[] ReconnectModalTests.PrimaryButtonClasses'>33</a> | 82 | 0 :heavy_check_mark: | 0 | 1 | 15 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReconnectModalTests.cs#L162' title='void ReconnectModalTests.RazorCss_HoldsNoColourFontSpacingBorderOrShadowDeclaration()'>162</a> | 65 | 1 :heavy_check_mark: | 0 | 2 | 19 / 10 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReconnectModalTests.cs#L50' title='string ReconnectModalTests.ReadReconnectModalCss()'>50</a> | 91 | 1 :heavy_check_mark: | 0 | 1 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReconnectModalTests.cs#L83' title='void ReconnectModalTests.Render_Dialog_HasBackdropClass()'>83</a> | 81 | 1 :heavy_check_mark: | 0 | 5 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReconnectModalTests.cs#L70' title='void ReconnectModalTests.Render_Dialog_HasCardSectionClasses()'>70</a> | 81 | 1 :heavy_check_mark: | 0 | 5 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReconnectModalTests.cs#L56' title='void ReconnectModalTests.Render_Dialog_KeepsIdAndDataNosnippetAttribute()'>56</a> | 77 | 1 :heavy_check_mark: | 0 | 5 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReconnectModalTests.cs#L133' title='void ReconnectModalTests.Render_MessageParagraph_KeepsVisibilityClassAndText(string visibleClass, string expectedText)'>133</a> | 69 | 1 :heavy_check_mark: | 0 | 6 | 16 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReconnectModalTests.cs#L146' title='void ReconnectModalTests.Render_RepeatedAttemptParagraph_KeepsVisibilityClassTextAndSecondsSpan()'>146</a> | 72 | 1 :heavy_check_mark: | 0 | 5 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReconnectModalTests.cs#L112' title='void ReconnectModalTests.Render_ResumeButton_IsPlainButtonWithPrimaryClassesIdAndVisibilityClasses()'>112</a> | 69 | 1 :heavy_check_mark: | 0 | 5 | 16 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReconnectModalTests.cs#L96' title='void ReconnectModalTests.Render_RetryButton_IsPlainButtonWithPrimaryClassesIdAndVisibilityClass()'>96</a> | 72 | 1 :heavy_check_mark: | 0 | 5 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReconnectModalTests.cs#L182' title='void ReconnectModalTests.Render_SpinnerRings_OnlyAnimateUnderMotionSafe()'>182</a> | 70 | 2 :heavy_check_mark: | 0 | 8 | 19 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReconnectModalTests.cs#L202' title='void ReconnectModalTests.Render_SpinnerRings_UseAccentBorderColour()'>202</a> | 72 | 2 :heavy_check_mark: | 0 | 8 | 18 / 6 |

<a href="#ReconnectModalTests-class-diagram">:link: to `ReconnectModalTests` class diagram</a>

<a href="#ui-tests-unit-components-layout">:top: back to UI.Tests.Unit.Components.Layout</a>

</details>

<details>
<summary>
  <strong id="releaselabeltests">
    ReleaseLabelTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ReleaseLabelTests` contains 5 members.
- 81 total lines of source code.
- Approximately 22 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReleaseLabelTests.cs#L28' title='void ReleaseLabelTests.FromDescribe_DescribeOutput_ReturnsExpectedLabelAndLink(string describeOutput, string expectedText, string expectedLink)'>28</a> | 68 | 1 :heavy_check_mark: | 0 | 4 | 22 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReleaseLabelTests.cs#L51' title='void ReleaseLabelTests.FromDescribe_EmptyOrGitSuffixedRepositoryUrl_ReturnsExpectedLink(string describeOutput, string repositoryUrl, string expectedText, string expectedLink)'>51</a> | 68 | 1 :heavy_check_mark: | 0 | 4 | 22 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReleaseLabelTests.cs#L69' title='void ReleaseLabelTests.FromDescribe_NonHttpsRepositoryUrl_ReturnsLabelWithNoLink(string describeOutput, string repositoryUrl, string expectedText)'>69</a> | 73 | 1 :heavy_check_mark: | 0 | 4 | 17 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReleaseLabelTests.cs#L84' title='void ReleaseLabelTests.FromDescribe_TrailingSlashRepositoryUrl_ReturnsLinkWithoutIt()'>84</a> | 85 | 1 :heavy_check_mark: | 0 | 3 | 12 / 2 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Layout/ReleaseLabelTests.cs#L16' title='string ReleaseLabelTests.RepositoryUrl'>16</a> | 93 | 0 :heavy_check_mark: | 0 | 0 | 1 / 1 |

<a href="#ReleaseLabelTests-class-diagram">:link: to `ReleaseLabelTests` class diagram</a>

<a href="#ui-tests-unit-components-layout">:top: back to UI.Tests.Unit.Components.Layout</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-unit-components-pages">
    UI.Tests.Unit.Components.Pages :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Unit.Components.Pages` namespace contains 2 named types.

- 2 named types.
- 172 total lines of source code.
- Approximately 40 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

<details>
<summary>
  <strong id="errortests">
    ErrorTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ErrorTests` contains 10 members.
- 112 total lines of source code.
- Approximately 27 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Pages/ErrorTests.cs#L22' title='IHostEnvironment ErrorTests._environment'>22</a> | 93 | 0 :heavy_check_mark: | 0 | 2 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Pages/ErrorTests.cs#L24' title='ErrorTests.ErrorTests()'>24</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Pages/ErrorTests.cs#L107' title='void ErrorTests.Render_InDevelopment_ShowsDevelopmentModeCard()'>107</a> | 83 | 1 :heavy_check_mark: | 0 | 5 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Pages/ErrorTests.cs#L120' title='void ErrorTests.Render_InProduction_DoesNotShowDevelopmentModeCard()'>120</a> | 83 | 1 :heavy_check_mark: | 0 | 5 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Pages/ErrorTests.cs#L67' title='void ErrorTests.Render_ShowsBackToHomeLink()'>67</a> | 77 | 1 :heavy_check_mark: | 0 | 5 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Pages/ErrorTests.cs#L54' title='void ErrorTests.Render_ShowsLead()'>54</a> | 81 | 1 :heavy_check_mark: | 0 | 4 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Pages/ErrorTests.cs#L30' title='void ErrorTests.Render_ShowsStatusCodeEyebrow()'>30</a> | 81 | 1 :heavy_check_mark: | 0 | 4 | 11 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Pages/ErrorTests.cs#L42' title='void ErrorTests.Render_ShowsTitle()'>42</a> | 87 | 1 :heavy_check_mark: | 0 | 4 | 11 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Pages/ErrorTests.cs#L95' title='void ErrorTests.Render_WithoutRequestId_DoesNotShowRequestIdBadge()'>95</a> | 89 | 1 :heavy_check_mark: | 0 | 4 | 11 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Pages/ErrorTests.cs#L81' title='void ErrorTests.Render_WithRequestId_ShowsRequestIdBadge()'>81</a> | 75 | 1 :heavy_check_mark: | 0 | 6 | 13 / 5 |

<a href="#ErrorTests-class-diagram">:link: to `ErrorTests` class diagram</a>

<a href="#ui-tests-unit-components-pages">:top: back to UI.Tests.Unit.Components.Pages</a>

</details>

<details>
<summary>
  <strong id="notfoundtests">
    NotFoundTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `NotFoundTests` contains 4 members.
- 54 total lines of source code.
- Approximately 13 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Pages/NotFoundTests.cs#L57' title='void NotFoundTests.Render_ShowsBackToHomeLink()'>57</a> | 77 | 1 :heavy_check_mark: | 0 | 5 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Pages/NotFoundTests.cs#L44' title='void NotFoundTests.Render_ShowsLead()'>44</a> | 81 | 1 :heavy_check_mark: | 0 | 4 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Pages/NotFoundTests.cs#L19' title='void NotFoundTests.Render_ShowsPageNotFoundHeading()'>19</a> | 81 | 1 :heavy_check_mark: | 0 | 5 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Pages/NotFoundTests.cs#L32' title='void NotFoundTests.Render_ShowsStatusCodeEyebrow()'>32</a> | 81 | 1 :heavy_check_mark: | 0 | 4 | 11 / 3 |

<a href="#NotFoundTests-class-diagram">:link: to `NotFoundTests` class diagram</a>

<a href="#ui-tests-unit-components-pages">:top: back to UI.Tests.Unit.Components.Pages</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-unit-components-features-palettes">
    UI.Tests.Unit.Components.Features.Palettes :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Unit.Components.Features.Palettes` namespace contains 5 named types.

- 5 named types.
- 576 total lines of source code.
- Approximately 186 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

<details>
<summary>
  <strong id="palettemenutests-fakeantiforgerystateprovider">
    PaletteMenuTests.FakeAntiforgeryStateProvider :heavy_check_mark:
  </strong>
</summary>
<br>

- The `PaletteMenuTests.FakeAntiforgeryStateProvider` contains 1 members.
- 5 total lines of source code.
- Approximately 1 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L301' title='AntiforgeryRequestToken? FakeAntiforgeryStateProvider.GetAntiforgeryToken()'>301</a> | 98 | 1 :heavy_check_mark: | 0 | 3 | 2 / 1 |

<a href="#PaletteMenuTests.FakeAntiforgeryStateProvider-class-diagram">:link: to `PaletteMenuTests.FakeAntiforgeryStateProvider` class diagram</a>

<a href="#ui-tests-unit-components-features-palettes">:top: back to UI.Tests.Unit.Components.Features.Palettes</a>

</details>

<details>
<summary>
  <strong id="paletteextensionstests">
    PaletteExtensionsTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `PaletteExtensionsTests` contains 11 members.
- 158 total lines of source code.
- Approximately 42 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteExtensionsTests.cs#L45' title='TheoryData<Palette> PaletteExtensionsTests.AllHues'>45</a> | 81 | 2 :heavy_check_mark: | 0 | 3 | 14 / 4 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteExtensionsTests.cs#L60' title='TheoryData<Palette> PaletteExtensionsTests.AllHuesExceptBlue'>60</a> | 76 | 2 :heavy_check_mark: | 0 | 3 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteExtensionsTests.cs#L163' title='void PaletteExtensionsTests.Default_ReturnsBlue()'>163</a> | 93 | 1 :heavy_check_mark: | 0 | 3 | 11 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteExtensionsTests.cs#L77' title='void PaletteExtensionsTests.FromCookie_KnownLowercaseName_ReturnsThatHue(string cookieValue, Palette expected)'>77</a> | 81 | 1 :heavy_check_mark: | 0 | 5 | 12 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteExtensionsTests.cs#L94' title='void PaletteExtensionsTests.FromCookie_NullEmptyWrongCaseOrUnknownValue_ReturnsBlue(string? cookieValue)'>94</a> | 72 | 1 :heavy_check_mark: | 0 | 5 | 16 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteExtensionsTests.cs#L22' title='string PaletteExtensionsTests.LowercaseName(Palette hue)'>22</a> | 86 | 1 :heavy_check_mark: | 0 | 3 | 5 / 2 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteExtensionsTests.cs#L24' title='TheoryData<string, Palette> PaletteExtensionsTests.LowercaseNameToHue'>24</a> | 87 | 2 :heavy_check_mark: | 0 | 3 | 20 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteExtensionsTests.cs#L150' title='void PaletteExtensionsTests.SwatchClass_EachHue_ReturnsBgHue500Class(Palette hue)'>150</a> | 76 | 1 :heavy_check_mark: | 0 | 5 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteExtensionsTests.cs#L107' title='void PaletteExtensionsTests.ToCookieValue_EachHue_ReturnsLowercaseNameAndRoundTripsThroughFromCookie(Palette hue)'>107</a> | 71 | 1 :heavy_check_mark: | 0 | 5 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteExtensionsTests.cs#L122' title='void PaletteExtensionsTests.ToDataPalette_Blue_ReturnsNull()'>122</a> | 93 | 1 :heavy_check_mark: | 0 | 3 | 11 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteExtensionsTests.cs#L135' title='void PaletteExtensionsTests.ToDataPalette_NonBlueHue_ReturnsLowercaseNameAndRoundTripsThroughFromCookie(Palette hue)'>135</a> | 73 | 1 :heavy_check_mark: | 0 | 6 | 14 / 5 |

<a href="#PaletteExtensionsTests-class-diagram">:link: to `PaletteExtensionsTests` class diagram</a>

<a href="#ui-tests-unit-components-features-palettes">:top: back to UI.Tests.Unit.Components.Features.Palettes</a>

</details>

<details>
<summary>
  <strong id="palettemenutests">
    PaletteMenuTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `PaletteMenuTests` contains 17 members.
- 282 total lines of source code.
- Approximately 104 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L39' title='PaletteMenuTests.PaletteMenuTests()'>39</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 4 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L25' title='string[] PaletteMenuTests.HueNames'>25</a> | 81 | 0 :heavy_check_mark: | 0 | 1 | 4 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L33' title='string[] PaletteMenuTests.HueValues'>33</a> | 81 | 0 :heavy_check_mark: | 0 | 1 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L106' title='void PaletteMenuTests.Render_Default_ButtonAccessibleNamesAreHueNamesInEnumOrder()'>106</a> | 77 | 1 :heavy_check_mark: | 0 | 6 | 12 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L119' title='void PaletteMenuTests.Render_Default_EachButtonHasAriaHiddenSwatchWithHueBackgroundClass()'>119</a> | 70 | 2 :heavy_check_mark: | 0 | 9 | 18 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L91' title='void PaletteMenuTests.Render_Default_Has17SubmitButtonsNamedPaletteWithHueValuesInEnumOrder()'>91</a> | 69 | 1 :heavy_check_mark: | 0 | 6 | 14 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L61' title='void PaletteMenuTests.Render_Default_IncludesAntiforgeryToken()'>61</a> | 86 | 1 :heavy_check_mark: | 0 | 4 | 12 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L45' title='void PaletteMenuTests.Render_Default_RendersSingleFormWithPostMethodDataEnhanceAndBaseRelativeAction()'>45</a> | 71 | 1 :heavy_check_mark: | 0 | 5 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L215' title='void PaletteMenuTests.Render_Desktop_PanelKeepsWhiteBackgroundAndDarkSlateBackground()'>215</a> | 72 | 1 :heavy_check_mark: | 0 | 6 | 16 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L187' title='void PaletteMenuTests.Render_Desktop_SummaryLabelledPaletteAndCurrentHueShowsItsSwatch(string? cookieValue, string expectedHueName, string expectedHueValue)'>187</a> | 58 | 2 :heavy_check_mark: | 0 | 8 | 29 / 15 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L249' title='void PaletteMenuTests.Render_Desktop_SummaryUsesAccentBorderNoSlateSurfaceAndMutedText()'>249</a> | 62 | 4 :heavy_check_mark: | 0 | 6 | 24 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L274' title='void PaletteMenuTests.Render_Desktop_WrapsFormInDetails()'>274</a> | 87 | 1 :heavy_check_mark: | 0 | 4 | 11 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L232' title='void PaletteMenuTests.Render_Mobile_FormSitsOnAWhiteAndDarkSlatePanel()'>232</a> | 68 | 1 :heavy_check_mark: | 0 | 6 | 16 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L286' title='void PaletteMenuTests.Render_Mobile_NoDetailsAndHeadingReadsPalette()'>286</a> | 72 | 1 :heavy_check_mark: | 0 | 5 | 13 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L171' title='void PaletteMenuTests.Render_NoCookie_BlueTileIsPressed()'>171</a> | 75 | 1 :heavy_check_mark: | 0 | 5 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L76' title='void PaletteMenuTests.Render_OnPage_ReturnUrlHiddenFieldHoldsCurrentPathAndQuery(string relativeUri, string expectedReturnUrl)'>76</a> | 69 | 1 :heavy_check_mark: | 0 | 6 | 16 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/PaletteMenuTests.cs#L141' title='void PaletteMenuTests.Render_WithPaletteCookie_MarksMatchingTilePressedAndOthersNot(string? cookieValue, string expectedCurrent)'>141</a> | 57 | 4 :heavy_check_mark: | 0 | 9 | 32 / 17 |

<a href="#PaletteMenuTests-class-diagram">:link: to `PaletteMenuTests` class diagram</a>

<a href="#ui-tests-unit-components-features-palettes">:top: back to UI.Tests.Unit.Components.Features.Palettes</a>

</details>

<details>
<summary>
  <strong id="setpalettecommandvalidatortests">
    SetPaletteCommandValidatorTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SetPaletteCommandValidatorTests` contains 5 members.
- 57 total lines of source code.
- Approximately 22 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/SetPaletteCommandValidatorTests.cs#L18' title='SetPaletteCommandValidator SetPaletteCommandValidatorTests._sut'>18</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/SetPaletteCommandValidatorTests.cs#L28' title='void SetPaletteCommandValidatorTests.Validate_EachOfTheSeventeenHueNames_Succeeds(string value)'>28</a> | 76 | 1 :heavy_check_mark: | 0 | 7 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/SetPaletteCommandValidatorTests.cs#L60' title='void SetPaletteCommandValidatorTests.Validate_InvalidValue_ErrorMessageDoesNotEchoThePostedValue()'>60</a> | 74 | 1 :heavy_check_mark: | 0 | 5 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/SetPaletteCommandValidatorTests.cs#L46' title='void SetPaletteCommandValidatorTests.Validate_UnknownEmptyOrMissingValue_FailsWithPaletteUnknownCode(string? value)'>46</a> | 65 | 1 :heavy_check_mark: | 0 | 7 | 18 / 10 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/SetPaletteCommandValidatorTests.cs#L20' title='TheoryData<string> SetPaletteCommandValidatorTests.ValidPaletteNames'>20</a> | 87 | 2 :heavy_check_mark: | 0 | 2 | 5 / 2 |

<a href="#SetPaletteCommandValidatorTests-class-diagram">:link: to `SetPaletteCommandValidatorTests` class diagram</a>

<a href="#ui-tests-unit-components-features-palettes">:top: back to UI.Tests.Unit.Components.Features.Palettes</a>

</details>

<details>
<summary>
  <strong id="setpalettehandlertests">
    SetPaletteHandlerTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SetPaletteHandlerTests` contains 6 members.
- 67 total lines of source code.
- Approximately 17 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/SetPaletteHandlerTests.cs#L22' title='SetPaletteHandler SetPaletteHandlerTests._sut'>22</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/SetPaletteHandlerTests.cs#L21' title='IValidator<SetPaletteCommand> SetPaletteHandlerTests._validator'>21</a> | 93 | 0 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/SetPaletteHandlerTests.cs#L24' title='SetPaletteHandlerTests.SetPaletteHandlerTests()'>24</a> | 95 | 1 :heavy_check_mark: | 0 | 3 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/SetPaletteHandlerTests.cs#L52' title='void SetPaletteHandlerTests.Handle_ValidatorAccepts_ReturnsSuccessfulResultWithMatchingPalette(string value, Palette expected)'>52</a> | 71 | 1 :heavy_check_mark: | 0 | 10 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/SetPaletteHandlerTests.cs#L67' title='void SetPaletteHandlerTests.Handle_ValidatorRejects_ReturnsFailedResultWithValidationErrorAndPaletteUnknownDetails()'>67</a> | 69 | 1 :heavy_check_mark: | 0 | 9 | 19 / 7 |
| Property | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Palettes/SetPaletteHandlerTests.cs#L29' title='TheoryData<string, Palette> SetPaletteHandlerTests.ValidValues'>29</a> | 87 | 2 :heavy_check_mark: | 0 | 3 | 20 / 2 |

<a href="#SetPaletteHandlerTests-class-diagram">:link: to `SetPaletteHandlerTests` class diagram</a>

<a href="#ui-tests-unit-components-features-palettes">:top: back to UI.Tests.Unit.Components.Features.Palettes</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-unit-components-features-profile">
    UI.Tests.Unit.Components.Features.Profile :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Unit.Components.Features.Profile` namespace contains 1 named types.

- 1 named types.
- 89 total lines of source code.
- Approximately 27 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="profilepagetests">
    ProfilePageTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ProfilePageTests` contains 5 members.
- 86 total lines of source code.
- Approximately 27 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Profile/ProfilePageTests.cs#L79' title='void ProfilePageTests.Render_User_ClaimTypeCellHasFontMonoTextXsBreakAllClasses()'>79</a> | 76 | 1 :heavy_check_mark: | 0 | 6 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Profile/ProfilePageTests.cs#L93' title='void ProfilePageTests.Render_User_ClaimValueCellHasWrapAnywhereClass()'>93</a> | 77 | 1 :heavy_check_mark: | 0 | 6 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Profile/ProfilePageTests.cs#L56' title='void ProfilePageTests.Render_User_ShowsOneTableRowPerClaim()'>56</a> | 61 | 2 :heavy_check_mark: | 0 | 9 | 22 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Profile/ProfilePageTests.cs#L23' title='void ProfilePageTests.Render_User_ShowsUserEyebrowProfileTitleAndSpecLead()'>23</a> | 74 | 1 :heavy_check_mark: | 0 | 4 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Profile/ProfilePageTests.cs#L38' title='void ProfilePageTests.Render_User_TableHeaderHasAccentBackgroundAndText()'>38</a> | 80 | 1 :heavy_check_mark: | 0 | 4 | 17 / 3 |

<a href="#ProfilePageTests-class-diagram">:link: to `ProfilePageTests` class diagram</a>

<a href="#ui-tests-unit-components-features-profile">:top: back to UI.Tests.Unit.Components.Features.Profile</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-unit-security">
    UI.Tests.Unit.Security :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Unit.Security` namespace contains 1 named types.

- 1 named types.
- 54 total lines of source code.
- Approximately 19 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

<details>
<summary>
  <strong id="localreturnurltests">
    LocalReturnUrlTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `LocalReturnUrlTests` contains 3 members.
- 51 total lines of source code.
- Approximately 19 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Security/LocalReturnUrlTests.cs#L20' title='void LocalReturnUrlTests.OrRoot_LocalPath_ReturnsUnchanged(string returnUrl)'>20</a> | 76 | 1 :heavy_check_mark: | 0 | 3 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Security/LocalReturnUrlTests.cs#L54' title='void LocalReturnUrlTests.OrRoot_NonAsciiLocalPath_ReturnsItPercentEncoded()'>54</a> | 87 | 1 :heavy_check_mark: | 0 | 2 | 11 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Security/LocalReturnUrlTests.cs#L42' title='void LocalReturnUrlTests.OrRoot_NonLocalPath_ReturnsRoot(string? returnUrl)'>42</a> | 64 | 1 :heavy_check_mark: | 0 | 4 | 21 / 12 |

<a href="#LocalReturnUrlTests-class-diagram">:link: to `LocalReturnUrlTests` class diagram</a>

<a href="#ui-tests-unit-security">:top: back to UI.Tests.Unit.Security</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-unit-components-shared">
    UI.Tests.Unit.Components.Shared :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Unit.Components.Shared` namespace contains 5 named types.

- 5 named types.
- 602 total lines of source code.
- Approximately 215 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

<details>
<summary>
  <strong id="badgetests">
    BadgeTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `BadgeTests` contains 4 members.
- 66 total lines of source code.
- Approximately 26 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/BadgeTests.cs#L17' title='void BadgeTests.Render_ChildContent_RendersText()'>17</a> | 78 | 1 :heavy_check_mark: | 0 | 4 | 12 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/BadgeTests.cs#L50' title='void BadgeTests.Render_ClassParameter_AppearsAfterComponentsOwnClasses()'>50</a> | 69 | 2 :heavy_check_mark: | 0 | 4 | 16 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/BadgeTests.cs#L36' title='void BadgeTests.Render_Tone_AppliesTheTonesDistinguishingClass(BadgeTone tone, string distinguishingClass)'>36</a> | 65 | 1 :heavy_check_mark: | 0 | 6 | 19 / 11 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/BadgeTests.cs#L67' title='void BadgeTests.Render_UnmatchedAttribute_ReachesRootElement()'>67</a> | 76 | 1 :heavy_check_mark: | 0 | 4 | 13 / 4 |

<a href="#BadgeTests-class-diagram">:link: to `BadgeTests` class diagram</a>

<a href="#ui-tests-unit-components-shared">:top: back to UI.Tests.Unit.Components.Shared</a>

</details>

<details>
<summary>
  <strong id="buttontests">
    ButtonTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ButtonTests` contains 9 members.
- 138 total lines of source code.
- Approximately 51 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/ButtonTests.cs#L17' title='void ButtonTests.Render_ChildContent_RendersText()'>17</a> | 78 | 1 :heavy_check_mark: | 0 | 4 | 12 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/ButtonTests.cs#L89' title='void ButtonTests.Render_ClassParameter_AppearsAfterComponentsOwnClasses()'>89</a> | 69 | 2 :heavy_check_mark: | 0 | 4 | 16 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/ButtonTests.cs#L44' title='void ButtonTests.Render_HrefSet_RendersAnchorWithHref()'>44</a> | 72 | 1 :heavy_check_mark: | 0 | 4 | 14 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/ButtonTests.cs#L120' title='void ButtonTests.Render_HrefSetWithClassParameter_AppearsAfterAnchorsOwnClasses()'>120</a> | 67 | 2 :heavy_check_mark: | 0 | 4 | 17 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/ButtonTests.cs#L138' title='void ButtonTests.Render_HrefSetWithUnmatchedAttribute_ReachesAnchor()'>138</a> | 73 | 1 :heavy_check_mark: | 0 | 4 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/ButtonTests.cs#L30' title='void ButtonTests.Render_HrefUnset_RendersButtonWithTypeButton()'>30</a> | 74 | 1 :heavy_check_mark: | 0 | 4 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/ButtonTests.cs#L75' title='void ButtonTests.Render_Kind_AppliesTheKindsDistinguishingClass(ButtonKind kind, string distinguishingClass)'>75</a> | 70 | 1 :heavy_check_mark: | 0 | 6 | 15 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/ButtonTests.cs#L59' title='void ButtonTests.Render_TypeOverride_OverridesTheDefaultButtonType()'>59</a> | 74 | 1 :heavy_check_mark: | 0 | 4 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/ButtonTests.cs#L106' title='void ButtonTests.Render_UnmatchedAttribute_ReachesRootElement()'>106</a> | 76 | 1 :heavy_check_mark: | 0 | 4 | 13 / 4 |

<a href="#ButtonTests-class-diagram">:link: to `ButtonTests` class diagram</a>

<a href="#ui-tests-unit-components-shared">:top: back to UI.Tests.Unit.Components.Shared</a>

</details>

<details>
<summary>
  <strong id="cardtests">
    CardTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `CardTests` contains 7 members.
- 113 total lines of source code.
- Approximately 46 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/CardTests.cs#L53' title='void CardTests.Render_ActionsSetWithoutTitle_RendersTitleRow()'>53</a> | 70 | 1 :heavy_check_mark: | 0 | 4 | 15 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/CardTests.cs#L19' title='void CardTests.Render_ChildContent_RendersBody()'>19</a> | 78 | 1 :heavy_check_mark: | 0 | 4 | 12 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/CardTests.cs#L98' title='void CardTests.Render_ClassParameter_AppearsAfterComponentsOwnClasses()'>98</a> | 67 | 2 :heavy_check_mark: | 0 | 4 | 17 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/CardTests.cs#L84' title='void CardTests.Render_Size_AppliesTheSizesDistinguishingClass(CardSize size, string distinguishingClass)'>84</a> | 70 | 1 :heavy_check_mark: | 0 | 6 | 15 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/CardTests.cs#L32' title='void CardTests.Render_TitleAndActionsSet_RendersTitleRowBeforeBody()'>32</a> | 62 | 1 :heavy_check_mark: | 0 | 6 | 20 / 12 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/CardTests.cs#L69' title='void CardTests.Render_TitleAndActionsUnset_RendersNoTitleRow()'>69</a> | 78 | 1 :heavy_check_mark: | 0 | 4 | 12 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/CardTests.cs#L116' title='void CardTests.Render_UnmatchedAttribute_ReachesRootElement()'>116</a> | 76 | 1 :heavy_check_mark: | 0 | 4 | 13 / 4 |

<a href="#CardTests-class-diagram">:link: to `CardTests` class diagram</a>

<a href="#ui-tests-unit-components-shared">:top: back to UI.Tests.Unit.Components.Shared</a>

</details>

<details>
<summary>
  <strong id="pageheadertests">
    PageHeaderTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `PageHeaderTests` contains 11 members.
- 172 total lines of source code.
- Approximately 58 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/PageHeaderTests.cs#L146' title='void PageHeaderTests.Render_ChildContentSet_RendersActionsRow()'>146</a> | 74 | 1 :heavy_check_mark: | 0 | 4 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/PageHeaderTests.cs#L160' title='void PageHeaderTests.Render_ClassParameter_AppearsAfterComponentsOwnClasses()'>160</a> | 71 | 2 :heavy_check_mark: | 0 | 4 | 14 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/PageHeaderTests.cs#L99' title='void PageHeaderTests.Render_Eyebrow_AddsTopMarginToHeadingOnlyAfterEyebrow(bool eyebrowSet)'>99</a> | 67 | 2 :heavy_check_mark: | 0 | 5 | 20 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/PageHeaderTests.cs#L46' title='void PageHeaderTests.Render_EyebrowSet_EyebrowPillHasAccentBackgroundAndText()'>46</a> | 71 | 1 :heavy_check_mark: | 0 | 5 | 14 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/PageHeaderTests.cs#L32' title='void PageHeaderTests.Render_EyebrowSet_RendersEyebrowPill()'>32</a> | 74 | 1 :heavy_check_mark: | 0 | 4 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/PageHeaderTests.cs#L84' title='void PageHeaderTests.Render_EyebrowUnset_RendersNoEyebrowPill()'>84</a> | 78 | 1 :heavy_check_mark: | 0 | 4 | 12 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/PageHeaderTests.cs#L118' title='void PageHeaderTests.Render_LeadSet_RendersLeadParagraph()'>118</a> | 69 | 1 :heavy_check_mark: | 0 | 5 | 14 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/PageHeaderTests.cs#L133' title='void PageHeaderTests.Render_LeadUnset_RendersNoLeadParagraph()'>133</a> | 78 | 1 :heavy_check_mark: | 0 | 4 | 12 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/PageHeaderTests.cs#L61' title='void PageHeaderTests.Render_Title_HeadingHasGradientTextFillClasses()'>61</a> | 74 | 1 :heavy_check_mark: | 0 | 4 | 22 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/PageHeaderTests.cs#L19' title='void PageHeaderTests.Render_Title_RendersHeading()'>19</a> | 78 | 1 :heavy_check_mark: | 0 | 4 | 12 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/PageHeaderTests.cs#L175' title='void PageHeaderTests.Render_UnmatchedAttribute_ReachesRootElement()'>175</a> | 76 | 1 :heavy_check_mark: | 0 | 4 | 13 / 4 |

<a href="#PageHeaderTests-class-diagram">:link: to `PageHeaderTests` class diagram</a>

<a href="#ui-tests-unit-components-shared">:top: back to UI.Tests.Unit.Components.Shared</a>

</details>

<details>
<summary>
  <strong id="stattiletests">
    StatTileTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `StatTileTests` contains 6 members.
- 98 total lines of source code.
- Approximately 34 lines of executable code.
- The highest cyclomatic complexity is 2 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/StatTileTests.cs#L80' title='void StatTileTests.Render_ClassParameter_AppearsAfterComponentsOwnClasses()'>80</a> | 67 | 2 :heavy_check_mark: | 0 | 4 | 17 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/StatTileTests.cs#L52' title='void StatTileTests.Render_LabelAndValue_LabelHasSlateTextClasses()'>52</a> | 74 | 1 :heavy_check_mark: | 0 | 4 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/StatTileTests.cs#L17' title='void StatTileTests.Render_LabelAndValue_RendersDtAndDd()'>17</a> | 72 | 1 :heavy_check_mark: | 0 | 4 | 14 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/StatTileTests.cs#L32' title='void StatTileTests.Render_LabelAndValue_TileHasAccentLeftBorderAndBackground()'>32</a> | 73 | 1 :heavy_check_mark: | 0 | 4 | 19 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/StatTileTests.cs#L66' title='void StatTileTests.Render_LabelAndValue_ValueHasAccentTextClasses()'>66</a> | 74 | 1 :heavy_check_mark: | 0 | 4 | 13 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Shared/StatTileTests.cs#L98' title='void StatTileTests.Render_UnmatchedAttribute_ReachesRootElement()'>98</a> | 73 | 1 :heavy_check_mark: | 0 | 4 | 14 / 5 |

<a href="#StatTileTests-class-diagram">:link: to `StatTileTests` class diagram</a>

<a href="#ui-tests-unit-components-shared">:top: back to UI.Tests.Unit.Components.Shared</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-unit-styles">
    UI.Tests.Unit.Styles :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Unit.Styles` namespace contains 1 named types.

- 1 named types.
- 194 total lines of source code.
- Approximately 71 lines of executable code.
- The highest cyclomatic complexity is 3 :heavy_check_mark:.

<details>
<summary>
  <strong id="apptailwindcsstests">
    AppTailwindCssTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `AppTailwindCssTests` contains 16 members.
- 191 total lines of source code.
- Approximately 71 lines of executable code.
- The highest cyclomatic complexity is 3 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L20' title='int[] AppTailwindCssTests.AccentStops'>20</a> | 82 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L164' title='void AppTailwindCssTests.AppTailwindCss_Blue_HasNoDataPaletteRule()'>164</a> | 86 | 1 :heavy_check_mark: | 0 | 2 | 11 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L80' title='void AppTailwindCssTests.AppTailwindCss_ContainsAccentThemeBlockMappedToBlue()'>80</a> | 62 | 1 :heavy_check_mark: | 0 | 2 | 21 / 12 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L102' title='void AppTailwindCssTests.AppTailwindCss_ContainsCustomDarkVariantForDataThemeAndPrefersColorScheme()'>102</a> | 74 | 1 :heavy_check_mark: | 0 | 2 | 14 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L192' title='void AppTailwindCssTests.AppTailwindCss_ContainsDarkScrollbarColorUnderDarkVariant()'>192</a> | 78 | 1 :heavy_check_mark: | 0 | 3 | 13 / 3 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L176' title='void AppTailwindCssTests.AppTailwindCss_ContainsRootAccentColorAndLightScrollbarColor()'>176</a> | 70 | 1 :heavy_check_mark: | 0 | 4 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L145' title='void AppTailwindCssTests.AppTailwindCss_EachHueExceptBlue_HasDataPaletteRuleSettingAllElevenAccentStops(string hue)'>145</a> | 54 | 2 :heavy_check_mark: | 0 | 3 | 34 / 22 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L117' title='void AppTailwindCssTests.AppTailwindCss_KeepsExistingH1FocusRule()'>117</a> | 86 | 1 :heavy_check_mark: | 0 | 2 | 11 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L30' title='Regex AppTailwindCssTests.DarkScrollbarColorBlockPattern()'>30</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L23' title='Regex AppTailwindCssTests.DataPaletteRulePattern()'>23</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 2 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L39' title='int AppTailwindCssTests.ExpectedSourceStop(string hue, int destStop)'>39</a> | 71 | 3 :heavy_check_mark: | 0 | 1 | 28 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L66' title='string AppTailwindCssTests.ExtractDataPaletteRuleBody(string css, string hue)'>66</a> | 77 | 3 :heavy_check_mark: | 0 | 3 | 12 / 4 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L16' title='string[] AppTailwindCssTests.HuesWithAccent500AtStop600'>16</a> | 86 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L18' title='string[] AppTailwindCssTests.HuesWithAccent500AtStop700'>18</a> | 87 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L32' title='string AppTailwindCssTests.ReadAppTailwindCss()'>32</a> | 91 | 1 :heavy_check_mark: | 0 | 1 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Styles/AppTailwindCssTests.cs#L27' title='Regex AppTailwindCssTests.RootRulePattern()'>27</a> | 93 | 1 :heavy_check_mark: | 0 | 2 | 3 / 2 |

<a href="#AppTailwindCssTests-class-diagram">:link: to `AppTailwindCssTests` class diagram</a>

<a href="#ui-tests-unit-styles">:top: back to UI.Tests.Unit.Styles</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-unit-components-features-themes">
    UI.Tests.Unit.Components.Features.Themes :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Unit.Components.Features.Themes` namespace contains 5 named types.

- 5 named types.
- 323 total lines of source code.
- Approximately 116 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

<details>
<summary>
  <strong id="themecontroltests-fakeantiforgerystateprovider">
    ThemeControlTests.FakeAntiforgeryStateProvider :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ThemeControlTests.FakeAntiforgeryStateProvider` contains 1 members.
- 5 total lines of source code.
- Approximately 1 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/ThemeControlTests.cs#L195' title='AntiforgeryRequestToken? FakeAntiforgeryStateProvider.GetAntiforgeryToken()'>195</a> | 98 | 1 :heavy_check_mark: | 0 | 3 | 2 / 1 |

<a href="#ThemeControlTests.FakeAntiforgeryStateProvider-class-diagram">:link: to `ThemeControlTests.FakeAntiforgeryStateProvider` class diagram</a>

<a href="#ui-tests-unit-components-features-themes">:top: back to UI.Tests.Unit.Components.Features.Themes</a>

</details>

<details>
<summary>
  <strong id="setthemecommandvalidatortests">
    SetThemeCommandValidatorTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SetThemeCommandValidatorTests` contains 3 members.
- 38 total lines of source code.
- Approximately 16 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/SetThemeCommandValidatorTests.cs#L18' title='SetThemeCommandValidator SetThemeCommandValidatorTests._sut'>18</a> | 93 | 0 :heavy_check_mark: | 0 | 1 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/SetThemeCommandValidatorTests.cs#L24' title='void SetThemeCommandValidatorTests.Validate_AcceptedValue_IsValid(string value)'>24</a> | 72 | 1 :heavy_check_mark: | 0 | 6 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/SetThemeCommandValidatorTests.cs#L41' title='void SetThemeCommandValidatorTests.Validate_UnknownEmptyOrMissingValue_FailsWithThemeUnknownErrorCode(string? value)'>41</a> | 67 | 1 :heavy_check_mark: | 0 | 7 | 17 / 9 |

<a href="#SetThemeCommandValidatorTests-class-diagram">:link: to `SetThemeCommandValidatorTests` class diagram</a>

<a href="#ui-tests-unit-components-features-themes">:top: back to UI.Tests.Unit.Components.Features.Themes</a>

</details>

<details>
<summary>
  <strong id="setthemehandlertests">
    SetThemeHandlerTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `SetThemeHandlerTests` contains 5 members.
- 48 total lines of source code.
- Approximately 17 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/SetThemeHandlerTests.cs#L22' title='SetThemeHandler SetThemeHandlerTests._sut'>22</a> | 100 | 0 :heavy_check_mark: | 0 | 1 | 1 / 0 |
| Field | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/SetThemeHandlerTests.cs#L21' title='IValidator<SetThemeCommand> SetThemeHandlerTests._validator'>21</a> | 93 | 0 :heavy_check_mark: | 0 | 3 | 1 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/SetThemeHandlerTests.cs#L24' title='SetThemeHandlerTests.SetThemeHandlerTests()'>24</a> | 95 | 1 :heavy_check_mark: | 0 | 3 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/SetThemeHandlerTests.cs#L48' title='void SetThemeHandlerTests.Handle_InvalidCommand_ReturnsFailedResultWithValidationErrorCodeAndThemeUnknownDetails()'>48</a> | 69 | 1 :heavy_check_mark: | 0 | 9 | 19 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/SetThemeHandlerTests.cs#L33' title='void SetThemeHandlerTests.Handle_ValidCommand_ReturnsSuccessfulResultWithMatchingTheme(string value, Theme expected)'>33</a> | 68 | 1 :heavy_check_mark: | 0 | 9 | 17 / 8 |

<a href="#SetThemeHandlerTests-class-diagram">:link: to `SetThemeHandlerTests` class diagram</a>

<a href="#ui-tests-unit-components-features-themes">:top: back to UI.Tests.Unit.Components.Features.Themes</a>

</details>

<details>
<summary>
  <strong id="themecontroltests">
    ThemeControlTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ThemeControlTests` contains 10 members.
- 176 total lines of source code.
- Approximately 65 lines of executable code.
- The highest cyclomatic complexity is 4 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/ThemeControlTests.cs#L25' title='ThemeControlTests.ThemeControlTests()'>25</a> | 100 | 1 :heavy_check_mark: | 0 | 2 | 4 / 1 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/ThemeControlTests.cs#L106' title='void ThemeControlTests.Render_Default_ButtonAccessibleNamesAreLightDarkSystemInOrder()'>106</a> | 76 | 1 :heavy_check_mark: | 0 | 6 | 12 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/ThemeControlTests.cs#L77' title='void ThemeControlTests.Render_Default_FormHasGroupRoleAndThemeAriaLabel()'>77</a> | 76 | 1 :heavy_check_mark: | 0 | 5 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/ThemeControlTests.cs#L91' title='void ThemeControlTests.Render_Default_HasThreeSubmitButtonsNamedThemeWithValuesLightDarkSystemInOrder()'>91</a> | 69 | 1 :heavy_check_mark: | 0 | 6 | 14 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/ThemeControlTests.cs#L47' title='void ThemeControlTests.Render_Default_IncludesAntiforgeryToken()'>47</a> | 86 | 1 :heavy_check_mark: | 0 | 4 | 12 / 2 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/ThemeControlTests.cs#L31' title='void ThemeControlTests.Render_Default_RendersSingleFormWithPostMethodDataEnhanceAndBaseRelativeAction()'>31</a> | 71 | 1 :heavy_check_mark: | 0 | 5 | 15 / 6 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/ThemeControlTests.cs#L155' title='void ThemeControlTests.Render_Desktop_ButtonNamesAreSrOnly()'>155</a> | 74 | 2 :heavy_check_mark: | 0 | 7 | 17 / 5 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/ThemeControlTests.cs#L173' title='void ThemeControlTests.Render_Mobile_ButtonNamesAreVisibleAndFormIsGridColumns3()'>173</a> | 66 | 2 :heavy_check_mark: | 0 | 7 | 20 / 9 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/ThemeControlTests.cs#L62' title='void ThemeControlTests.Render_OnPage_ReturnUrlHiddenFieldHoldsCurrentPathAndQuery(string relativeUri, string expectedReturnUrl)'>62</a> | 69 | 1 :heavy_check_mark: | 0 | 6 | 16 / 7 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/ThemeControlTests.cs#L123' title='void ThemeControlTests.Render_WithThemeCookie_MarksMatchingButtonPressedAndAccentedAndOthersNot(string? cookieValue, string expectedCurrent)'>123</a> | 55 | 4 :heavy_check_mark: | 0 | 9 | 35 / 20 |

<a href="#ThemeControlTests-class-diagram">:link: to `ThemeControlTests` class diagram</a>

<a href="#ui-tests-unit-components-features-themes">:top: back to UI.Tests.Unit.Components.Features.Themes</a>

</details>

<details>
<summary>
  <strong id="themeextensionstests">
    ThemeExtensionsTests :heavy_check_mark:
  </strong>
</summary>
<br>

- The `ThemeExtensionsTests` contains 3 members.
- 49 total lines of source code.
- Approximately 17 lines of executable code.
- The highest cyclomatic complexity is 1 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/ThemeExtensionsTests.cs#L19' title='void ThemeExtensionsTests.FromCookie_LightOrDark_ReturnsMatchingTheme(string value, Theme expected)'>19</a> | 78 | 1 :heavy_check_mark: | 0 | 4 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/ThemeExtensionsTests.cs#L37' title='void ThemeExtensionsTests.FromCookie_NullEmptyWrongCaseOrUnknownValue_ReturnsSystem(string? value)'>37</a> | 70 | 1 :heavy_check_mark: | 0 | 5 | 17 / 8 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/Components/Features/Themes/ThemeExtensionsTests.cs#L52' title='void ThemeExtensionsTests.ToDataTheme_EachTheme_ReturnsLowercaseNameOrNullForSystem(Theme theme, string? expected)'>52</a> | 75 | 1 :heavy_check_mark: | 0 | 5 | 14 / 5 |

<a href="#ThemeExtensionsTests-class-diagram">:link: to `ThemeExtensionsTests` class diagram</a>

<a href="#ui-tests-unit-components-features-themes">:top: back to UI.Tests.Unit.Components.Features.Themes</a>

</details>

</details>

<details>
<summary>
  <strong id="ui-tests-unit">
    UI.Tests.Unit :heavy_check_mark:
  </strong>
</summary>
<br>

The `UI.Tests.Unit` namespace contains 1 named types.

- 1 named types.
- 35 total lines of source code.
- Approximately 6 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

<details>
<summary>
  <strong id="repositoryfiles">
    RepositoryFiles :heavy_check_mark:
  </strong>
</summary>
<br>

- The `RepositoryFiles` contains 2 members.
- 24 total lines of source code.
- Approximately 6 lines of executable code.
- The highest cyclomatic complexity is 5 :heavy_check_mark:.

| Member kind | Line number | Maintainability index | Cyclomatic complexity | Depth of inheritance | Class coupling | Lines of source / executable code |
| :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/RepositoryFiles.cs#L22' title='string RepositoryFiles.FindRepositoryRoot()'>22</a> | 75 | 5 :heavy_check_mark: | 0 | 5 | 13 / 4 |
| Method | <a href='https://github.com/mpaulosky/Auth0_Management/blob/main/tests/UI.Tests.Unit/RepositoryFiles.cs#L15' title='string RepositoryFiles.ReadAllText(params string[] pathFromRepositoryRoot)'>15</a> | 86 | 1 :heavy_check_mark: | 0 | 3 | 6 / 2 |

<a href="#RepositoryFiles-class-diagram">:link: to `RepositoryFiles` class diagram</a>

<a href="#ui-tests-unit">:top: back to UI.Tests.Unit</a>

</details>

</details>

<a href="#ui-tests-unit">:top: back to UI.Tests.Unit</a>

## Metric definitions

  - **Maintainability index**: Measures ease of code maintenance. Higher values are better.
  - **Cyclomatic complexity**: Measures the number of branches. Lower values are better.
  - **Depth of inheritance**: Measures length of object inheritance hierarchy. Lower values are better.
  - **Class coupling**: Measures the number of classes that are referenced. Lower values are better.
  - **Lines of source code**: Exact number of lines of source code. Lower values are better.
  - **Lines of executable code**: Approximates the lines of executable code. Lower values are better.

## Mermaid class diagrams

<div id="Result-class-diagram"></div>

##### `Result` class diagram

```mermaid
classDiagram
class Result{
    +bool Success
    +bool Failure
    +string? Error
    +ResultErrorCode ErrorCode
    +object? Details
    +.ctor(bool success, string? errorMessage = null, ResultErrorCode errorCode = default(ResultErrorCode), object? details = null) Result
    +Ok()$ Result
    +Fail(string errorMessage)$ Result
    +Fail(string errorMessage, ResultErrorCode code)$ Result
    +Fail(string errorMessage, ResultErrorCode code, object? details)$ Result
    +Ok<T>(T value)$ Result<T>
    +Fail<T>(string errorMessage)$ Result<T>
    +Fail<T>(string errorMessage, ResultErrorCode code)$ Result<T>
    +Fail<T>(string errorMessage, ResultErrorCode code, object? details)$ Result<T>
    +FromValue<T>(T? value)$ Result<T>
}

```

<div id="Result&lt;T&gt;-class-diagram"></div>

##### `Result<T>` class diagram

```mermaid
classDiagram
class Result<T>{
    -string NullValueError$
    +T? Value
    +t(T? value, bool success, string? errorMessage = null, ResultErrorCode errorCode = default(ResultErrorCode), object? details = null) void
    +ToValue() T?
    +Ok(T? value)$ Result<T>
    +FromValue(T? value)$ Result<T>
    +Fail(string errorMessage)$ Result<T>
    +Fail(string errorMessage, ResultErrorCode code)$ Result<T>
    +Fail(string errorMessage, ResultErrorCode code, object? details)$ Result<T>
    +esult<T>(T? value)$ Result<T>.implicit
}

```

<div id="ResultErrorCode-class-diagram"></div>

##### `ResultErrorCode` class diagram

```mermaid
classDiagram
class ResultErrorCode{
    -None$
    -Concurrency$
    -NotFound$
    -Validation$
    -Conflict$
    -Unauthorized$
}

```

<div id="ApplicationConstants-class-diagram"></div>

##### `ApplicationConstants` class diagram

```mermaid
classDiagram
class ApplicationConstants{
    -string AdminPolicy$
    -string AdminRole$
    -string ThemeCookie$
    -string PaletteCookie$
    -string Website$
    -string AppName$
}

```

<div id="AssemblyMarker-class-diagram"></div>

##### `AssemblyMarker` class diagram

```mermaid
classDiagram
class AssemblyMarker{
}

```

<div id="ServiceDefaultsExtensions-class-diagram"></div>

##### `ServiceDefaultsExtensions` class diagram

```mermaid
classDiagram
class ServiceDefaultsExtensions{
    -string HealthEndpointPath$
    -string AlivenessEndpointPath$
    -string LiveTag$
    +AddServiceDefaults<TBuilder>(TBuilder builder)$ TBuilder
    +MapDefaultEndpoints(WebApplication app)$ WebApplication
    +ConfigureOpenTelemetry(IHostApplicationBuilder builder)$ void
    +IsHealthEndpoint(PathString path)$ bool
}

```

<div id="Auth0Options-class-diagram"></div>

##### `Auth0Options` class diagram

```mermaid
classDiagram
class Auth0Options{
    -string SectionName$
    -string DefaultRoleClaimType$
    +string Domain
    +string ClientId
    +string ClientSecret
    +string RoleClaimType
}

```

<div id="AuthenticationEndpoints-class-diagram"></div>

##### `AuthenticationEndpoints` class diagram

```mermaid
classDiagram
class AuthenticationEndpoints{
    -string LoginPath$
    -string LogoutPath$
    -string AccessDeniedPath$
    +MapAuthenticationEndpoints(IEndpointRouteBuilder endpoints)$ IEndpointRouteBuilder
    +Login(string? returnUrl)$ ChallengeHttpResult
    +LogoutMethodNotAllowed(HttpResponse response)$ StatusCodeHttpResult
    +LogoutAsync(HttpContext context, IAntiforgery antiforgery)$ Task<Results<SignOutHttpResult, RedirectHttpResult>>
}

```

<div id="AuthenticationFeature-class-diagram"></div>

##### `AuthenticationFeature` class diagram

```mermaid
classDiagram
class AuthenticationFeature{
    +AddAuthenticationFeature(IServiceCollection services, IConfiguration configuration)$ IServiceCollection
    +WithRelativeRedirectUri(Func<RedirectContext<CookieAuthenticationOptions>, Task> redirect)$ Func<RedirectContext<CookieAuthenticationOptions>, Task>
}

```

<div id="GreetingName-class-diagram"></div>

##### `GreetingName` class diagram

```mermaid
classDiagram
class GreetingName{
    -string NameClaimType$
    -string NicknameClaimType$
    -string EmailClaimType$
    -string[] ClaimTypesInOrder$
    +For(ClaimsPrincipal user)$ string?
}

```

<div id="RoleClaimsTransformation-class-diagram"></div>

##### `RoleClaimsTransformation` class diagram

```mermaid
classDiagram
class RoleClaimsTransformation{
    -string _roleClaimType
    +.ctor(IOptions<Auth0Options> options) RoleClaimsTransformation
    +TransformAsync(ClaimsPrincipal principal) Task<ClaimsPrincipal>
    +ParseRoles(string value)$ IEnumerable<string>
    +TryParseJsonArray(string value, out string[]? roles)$ bool
}

```

<div id="BuildInfo-class-diagram"></div>

##### `BuildInfo` class diagram

```mermaid
classDiagram
IEquatable~BuildInfo~ <|-- BuildInfo : implements
class BuildInfo{
    +string Release
    +string Commit
    +string RepositoryUrl
    +.ctor(string Release, string Commit, string RepositoryUrl) BuildInfo
}

```

<div id="CommitLabel-class-diagram"></div>

##### `CommitLabel` class diagram

```mermaid
classDiagram
IEquatable~CommitLabel~ <|-- CommitLabel : implements
class CommitLabel{
    -int ShortLength$
    +string Text
    +string Link
    +.ctor(string Text, string Link) CommitLabel
    +FromCommit(string commit, string repositoryUrl)$ CommitLabel
}

```

<div id="ReleaseLabel-class-diagram"></div>

##### `ReleaseLabel` class diagram

```mermaid
classDiagram
IEquatable~ReleaseLabel~ <|-- ReleaseLabel : implements
class ReleaseLabel{
    -string NoRelease$
    +string Text
    +string Link
    +.ctor(string Text, string Link) ReleaseLabel
    +FromDescribe(string describeOutput, string repositoryUrl)$ ReleaseLabel
}

```

<div id="RepositoryLink-class-diagram"></div>

##### `RepositoryLink` class diagram

```mermaid
classDiagram
class RepositoryLink{
    +BaseFrom(string repositoryUrl)$ string
}

```

<div id="Palette-class-diagram"></div>

##### `Palette` class diagram

```mermaid
classDiagram
class Palette{
    -Red$
    -Orange$
    -Amber$
    -Yellow$
    -Lime$
    -Green$
    -Emerald$
    -Teal$
    -Cyan$
    -Sky$
    -Blue$
    -Indigo$
    -Violet$
    -Purple$
    -Fuchsia$
    -Pink$
    -Rose$
}

```

<div id="PaletteEndpoints-class-diagram"></div>

##### `PaletteEndpoints` class diagram

```mermaid
classDiagram
class PaletteEndpoints{
    -string Path$
    +MapPaletteEndpoints(IEndpointRouteBuilder endpoints)$ IEndpointRouteBuilder
    +MethodNotAllowed(HttpResponse response)$ StatusCodeHttpResult
    +PostAsync(HttpContext context, IAntiforgery antiforgery, SetPaletteHandler handler)$ Task<Results<RedirectHttpResult, ProblemHttpResult>>
    +PaletteCookieOptions()$ CookieOptions
}

```

<div id="PaletteExtensions-class-diagram"></div>

##### `PaletteExtensions` class diagram

```mermaid
classDiagram
class PaletteExtensions{
    +Palette Default$
    +.ctor(Palette palette) PaletteExtensions
    +FromCookie(string? value)$ Palette
    +ToCookieValue() string
    +ToDataPalette() string?
    +SwatchClass() string
}

```

<div id="PaletteFeature-class-diagram"></div>

##### `PaletteFeature` class diagram

```mermaid
classDiagram
class PaletteFeature{
    +AddPaletteFeature(IServiceCollection services)$ IServiceCollection
}

```

<div id="SetPaletteCommand-class-diagram"></div>

##### `SetPaletteCommand` class diagram

```mermaid
classDiagram
IEquatable~SetPaletteCommand~ <|-- SetPaletteCommand : implements
class SetPaletteCommand{
    +string? Value
    +.ctor(string? Value) SetPaletteCommand
}

```

<div id="SetPaletteCommandValidator-class-diagram"></div>

##### `SetPaletteCommandValidator` class diagram

```mermaid
classDiagram
class SetPaletteCommandValidator{
    -HashSet<string> HueNames$
    +.ctor() SetPaletteCommandValidator
}

```

<div id="SetPaletteHandler-class-diagram"></div>

##### `SetPaletteHandler` class diagram

```mermaid
classDiagram
class SetPaletteHandler{
    -IValidator<SetPaletteCommand> _validator
    +.ctor(IValidator<SetPaletteCommand> validator) SetPaletteHandler
    +Handle(SetPaletteCommand command) Result<Palette>
}

```

<div id="LocalReturnUrl-class-diagram"></div>

##### `LocalReturnUrl` class diagram

```mermaid
classDiagram
class LocalReturnUrl{
    -Uri s_anyOrigin$
    +OrRoot(string? returnUrl)$ string
    +IsLocal(string? returnUrl)$ bool
}

```

<div id="BadgeTone-class-diagram"></div>

##### `BadgeTone` class diagram

```mermaid
classDiagram
class BadgeTone{
    -Neutral$
    -Accent$
    -Sky$
    -Violet$
    -Emerald$
    -Amber$
}

```

<div id="ButtonKind-class-diagram"></div>

##### `ButtonKind` class diagram

```mermaid
classDiagram
class ButtonKind{
    -Primary$
    -Secondary$
}

```

<div id="CardSize-class-diagram"></div>

##### `CardSize` class diagram

```mermaid
classDiagram
class CardSize{
    -Hero$
    -Section$
}

```

<div id="SetThemeCommand-class-diagram"></div>

##### `SetThemeCommand` class diagram

```mermaid
classDiagram
IEquatable~SetThemeCommand~ <|-- SetThemeCommand : implements
class SetThemeCommand{
    +string? Value
    +.ctor(string? Value) SetThemeCommand
}

```

<div id="SetThemeCommandValidator-class-diagram"></div>

##### `SetThemeCommandValidator` class diagram

```mermaid
classDiagram
class SetThemeCommandValidator{
    +.ctor() SetThemeCommandValidator
}

```

<div id="SetThemeHandler-class-diagram"></div>

##### `SetThemeHandler` class diagram

```mermaid
classDiagram
class SetThemeHandler{
    -IValidator<SetThemeCommand> _validator
    +.ctor(IValidator<SetThemeCommand> validator) SetThemeHandler
    +Handle(SetThemeCommand command) Result<Theme>
}

```

<div id="Theme-class-diagram"></div>

##### `Theme` class diagram

```mermaid
classDiagram
class Theme{
    -System$
    -Light$
    -Dark$
}

```

<div id="ThemeEndpoints-class-diagram"></div>

##### `ThemeEndpoints` class diagram

```mermaid
classDiagram
class ThemeEndpoints{
    -string Path$
    +MapThemeEndpoints(IEndpointRouteBuilder endpoints)$ IEndpointRouteBuilder
    +MethodNotAllowed(HttpResponse response)$ StatusCodeHttpResult
    +SetThemeAsync(HttpContext context, IAntiforgery antiforgery, SetThemeHandler handler)$ Task<Results<RedirectHttpResult, ProblemHttpResult>>
    +CreateCookieOptions()$ CookieOptions
}

```

<div id="ThemeExtensions-class-diagram"></div>

##### `ThemeExtensions` class diagram

```mermaid
classDiagram
class ThemeExtensions{
    +.ctor(Theme theme) ThemeExtensions
}

```

<div id="ThemeFeature-class-diagram"></div>

##### `ThemeFeature` class diagram

```mermaid
classDiagram
class ThemeFeature{
    +AddThemeFeature(IServiceCollection services)$ IServiceCollection
}

```

<div id="AppHostTests-class-diagram"></div>

##### `AppHostTests` class diagram

```mermaid
classDiagram
class AppHostTests{
    -TimeSpan s_startupTimeout$
    -DistributedApplication? _application
    +InitializeAsync() ValueTask
    +DisposeAsync() ValueTask
    +GetRoot_WebAppResource_ReturnsOk() Task
}

```

<div id="LaunchProfileTests-class-diagram"></div>

##### `LaunchProfileTests` class diagram

```mermaid
classDiagram
class LaunchProfileTests{
    +WebApp_AppHostLaunchProfile_UsesTheUIProfileOfTheSameName(string launchProfile, string[] expectedSchemes) Task
}

```

<div id="RoleClaimTypeForwardingTests-class-diagram"></div>

##### `RoleClaimTypeForwardingTests` class diagram

```mermaid
classDiagram
class RoleClaimTypeForwardingTests{
    +WebApp_RoleClaimTypeConfigured_ReceivesIt() Task
    +WebApp_RoleClaimTypeNotConfigured_KeepsItsOwnDefault() Task
    +GetWebAppEnvironmentAsync(IDistributedApplicationTestingBuilder builder)$ Task<Dictionary<string, string>>
}

```

<div id="AlphaComponent-class-diagram"></div>

##### `AlphaComponent` class diagram

```mermaid
classDiagram
class AlphaComponent{
}

```

<div id="BetaComponent-class-diagram"></div>

##### `BetaComponent` class diagram

```mermaid
classDiagram
class BetaComponent{
    -AlphaComponent Alpha
}

```

<div id="PnpmYaml.-class-diagram"></div>

##### `PnpmYaml.` class diagram

```mermaid
classDiagram
IEquatable~~ <|--  : implements
class {
}

```

<div id="PnpmYaml-class-diagram"></div>

##### `PnpmYaml` class diagram

```mermaid
classDiagram
class PnpmYaml{
    -IReadOnlyList<YamlLine> _lines
    +.ctor(IReadOnlyList<YamlLine> lines) PnpmYaml
    +Parse(string? content)$ PnpmYaml
    +FindScalar(params string[] path) string?
    +FindSequence(params string[] path) IReadOnlyList<string>
    +FindMapping(params string[] path) IReadOnlyDictionary<string, string>
    +FindNode(string[] path) YamlNode?
    +FindChild(IReadOnlyList<YamlLine> scope, string key)$ YamlNode?
    +ChildLines(IReadOnlyList<YamlLine> scope)$ List<YamlLine>
    +IndexOf(IReadOnlyList<YamlLine> scope, YamlLine target)$ int
    +SplitKey(string text)$ (string Key, string Value)
    +SplitFlow(string content)$ string[]
    +StripComment(string line)$ string
    +Unquote(string value)$ string
}

```

<div id="PnpmYamlTests-class-diagram"></div>

##### `PnpmYamlTests` class diagram

```mermaid
classDiagram
class PnpmYamlTests{
    +FindSequence_BlockOrFlowStyle_ReturnsUnquotedItems(string yaml) void
    +FindMapping_BlockOrFlowStyle_ReturnsUnquotedPairs(string yaml) void
    +FindScalar_NestedLockfileImporter_ReturnsOnlyThatImportersValue() void
    +FindNodes_MissingPath_ReturnNothing(string yaml) void
}

```

<div id="ProjectReferenceRule-class-diagram"></div>

##### `ProjectReferenceRule` class diagram

```mermaid
classDiagram
class ProjectReferenceRule{
    +FindForbiddenProjectReferences(Assembly assembly, IReadOnlySet<string> allowed)$ IReadOnlyList<string>
    +FindProjectAssemblyNames()$ HashSet<string>
    +FindRepositoryRoot()$ string
}

```

<div id="ProjectReferenceRuleTests-class-diagram"></div>

##### `ProjectReferenceRuleTests` class diagram

```mermaid
classDiagram
class ProjectReferenceRuleTests{
    +FindForbiddenProjectReferences_AssemblyReferencesDisallowedProject_ReturnsItsName() void
    +FindForbiddenProjectReferences_AssemblyHasNoDisallowedReferences_ReturnsEmpty() void
}

```

<div id="SharedDependencyRule-class-diagram"></div>

##### `SharedDependencyRule` class diagram

```mermaid
classDiagram
class SharedDependencyRule{
    +FindFeatureDependencies(Assembly assembly, string sharedNamespace, string featuresNamespace)$ IReadOnlyList<string>
}

```

<div id="SharedDependencyRuleTests-class-diagram"></div>

##### `SharedDependencyRuleTests` class diagram

```mermaid
classDiagram
class SharedDependencyRuleTests{
    -string FixturesSharedNamespace$
    -string FixturesFeaturesNamespace$
    +FindFeatureDependencies_SharedWidgetReferencesAlpha_ReturnsOnlySharedWidget() void
}

```

<div id="SliceDependencyRule-class-diagram"></div>

##### `SliceDependencyRule` class diagram

```mermaid
classDiagram
class SliceDependencyRule{
    +FindSliceNames(Assembly assembly, string featuresNamespace)$ IReadOnlyList<string>
    +FindCrossSliceDependencies(Assembly assembly, string featuresNamespace)$ IReadOnlyList<string>
}

```

<div id="SliceDependencyRuleTests-class-diagram"></div>

##### `SliceDependencyRuleTests` class diagram

```mermaid
classDiagram
class SliceDependencyRuleTests{
    -string FixturesFeaturesNamespace$
    +FindSliceNames_FixtureAssembly_ReturnsAlphaAndBeta() void
    +FindCrossSliceDependencies_BetaReferencesAlpha_ReturnsOnlyBetaComponent() void
}

```

<div id="WindowsPathRule-class-diagram"></div>

##### `WindowsPathRule` class diagram

```mermaid
classDiagram
class WindowsPathRule{
    -int MaxPathLength$
    -int CloneRootBudget$
    -int MaxTrackedPathLength$
    -int MaxDirectoryPathLength$
    -int MaxTrackedDirectoryLength$
    -HashSet<string> s_reservedNames$
    -SearchValues<char> s_forbidden$
    +FindViolations(IEnumerable<string> paths)$ IReadOnlyList<string>
    +DirectoryLengthViolations(IEnumerable<string> paths)$ IEnumerable<string>
    +NameViolations(string path)$ IEnumerable<string>
    +CaseCollisions(IEnumerable<string> paths)$ IEnumerable<string>
    +Describe(char c)$ string
}

```

<div id="WindowsPathRuleTests-class-diagram"></div>

##### `WindowsPathRuleTests` class diagram

```mermaid
classDiagram
class WindowsPathRuleTests{
    +FindViolations_ForbiddenCharacter_IsReported(string path) void
    +FindViolations_NameEndingInDotOrSpace_IsReported(string path) void
    +FindViolations_ReservedDeviceName_IsReported(string path) void
    +FindViolations_NameWindowsAllows_IsNotReported(string path) void
    +FindViolations_PathAtTrackedPathLimit_IsNotReported() void
    +FindViolations_PathOverTrackedPathLimit_IsReported() void
    +FindViolations_FolderAtTrackedDirectoryLimit_IsNotReported() void
    +FindViolations_FolderOverTrackedDirectoryLimit_IsReported() void
    +FindViolations_FolderOverTrackedDirectoryLimitHoldingSeveralFiles_IsReportedOnce() void
    +FindViolations_FilesDifferingOnlyInCase_AreReported() void
    +FindViolations_FoldersDifferingOnlyInCase_AreReported() void
    +FindViolations_FileAndFolderDifferingOnlyInCase_AreReported() void
    +FindViolations_NonAsciiNamesDifferingOnlyInCase_AreReported() void
    +FindViolations_DistinctPaths_AreNotReported() void
}

```

<div id="PnpmYaml.YamlLine-class-diagram"></div>

##### `PnpmYaml.YamlLine` class diagram

```mermaid
classDiagram
IEquatable~YamlLine~ <|-- YamlLine : implements
class YamlLine{
    +int Indent
    +string Text
    +.ctor(int Indent, string Text) YamlLine
}

```

<div id="PnpmYaml.YamlNode-class-diagram"></div>

##### `PnpmYaml.YamlNode` class diagram

```mermaid
classDiagram
class YamlNode{
}

```

<div id="SharedWidget-class-diagram"></div>

##### `SharedWidget` class diagram

```mermaid
classDiagram
class SharedWidget{
    -AlphaComponent Alpha
}

```

<div id="AdrLinkTests-class-diagram"></div>

##### `AdrLinkTests` class diagram

```mermaid
classDiagram
class AdrLinkTests{
    -string RepositoryRoot$
    -string AdrDirectory$
    -HashSet<string> s_skippedDirectories$
    -HashSet<string> s_scannedExtensions$
    +RepositoryFiles_AdrFileLinks_ResolveToARecord() void
    +SourceAndTests_AdrNumbersCited_HaveARecord() void
    +FindUnresolvedAdrLinks_LinkToAMissingRecord_IsReported(string linkingDirectory, string markdown) void
    +FindUnresolvedAdrLinks_LinkToARecord_IsNotReported(string linkingDirectory, string markdown) void
    +MarkdownFiles_RelativeAdrLinks_ResolveFromTheLinkingFile() void
    +FindUnresolvedAdrLinks(string linkingDirectory, string markdown)$ List<string>
    +EnumerateScannedFiles(string directory)$ IEnumerable<string>
    +AdrPathPattern()$ Regex
    +SiblingAdrLinkPattern()$ Regex
    +RelativeAdrLinkPattern()$ Regex
    +AdrFileNamePattern()$ Regex
    +AdrNumberPattern()$ Regex
}

```

<div id="AspireConfigTests-class-diagram"></div>

##### `AspireConfigTests` class diagram

```mermaid
classDiagram
class AspireConfigTests{
    +AspireConfigJson_RepositoryRoot_Exists() void
    +AspireConfigJson_AppHostFolder_DoesNotExist() void
}

```

<div id="CentralPackageManagementTests-class-diagram"></div>

##### `CentralPackageManagementTests` class diagram

```mermaid
classDiagram
class CentralPackageManagementTests{
    +VersionedPackageReferencePattern()$ Regex
    +ProjectSdkPattern()$ Regex
    +AspireHostingAppHostVersionPattern()$ Regex
    +AspireHostingDotnetVersionPattern()$ Regex
    +SourceProjectFiles_PackageReferences_HaveNoVersionAttribute() void
    +DirectoryPackagesProps_PackageVersions_ExcludeResilienceAndServiceDiscovery() void
    +AppHostCsproj_Sdk_IsMicrosoftNetSdk() void
    +AppHostCsproj_AspireCliInvocationMode_IsDnxPinned() void
    +DirectoryPackagesProps_AspireHostingDotnetVersion_MatchesAspireHostingAppHostVersion() void
}

```

<div id="DomainTests-class-diagram"></div>

##### `DomainTests` class diagram

```mermaid
classDiagram
class DomainTests{
    +DomainTypes_ForbiddenDependency_HaveNoDependencyOnIt(string forbiddenNamespace) void
}

```

<div id="PnpmWorkspaceTests-class-diagram"></div>

##### `PnpmWorkspaceTests` class diagram

```mermaid
classDiagram
class PnpmWorkspaceTests{
    -string UiImporter$
    -string TailwindCli$
    -string RepositoryRoot$
    +PnpmWorkspaceYaml_Packages_IncludesUiProject() void
    +PnpmWorkspaceYaml_AllowBuilds_DecidesParcelWatcher() void
    +PnpmWorkspaceYaml_VerifyDepsBeforeRun_IsError() void
    +PnpmLockYaml_UiImporterTailwindCli_SpecifierMatchesPackageJson() void
    +PnpmLockYaml_UiImporterTailwindCli_VersionSatisfiesPackageJsonRange() void
    +ReadYaml(string fileName)$ PnpmYaml
    +ReadUiTailwindCliRange()$ string
    +NormalizePath(string path)$ string
    +Satisfies(string lockedVersion, string range)$ bool
    +ParseVersion(string text)$ Version
}

```

<div id="ReleaseDomainTermTests-class-diagram"></div>

##### `ReleaseDomainTermTests` class diagram

```mermaid
classDiagram
class ReleaseDomainTermTests{
    +ContextMarkdown_ReleaseTerm_IsDefined() void
}

```

<div id="ServiceDefaultsTests-class-diagram"></div>

##### `ServiceDefaultsTests` class diagram

```mermaid
classDiagram
class ServiceDefaultsTests{
    +ServiceDefaultsAssembly_ReferencedAssemblies_HasNoProjectReference() void
}

```

<div id="TargetFrameworkTests-class-diagram"></div>

##### `TargetFrameworkTests` class diagram

```mermaid
classDiagram
class TargetFrameworkTests{
    -string ExpectedTargetFramework$
    -string _scriptsFolder$
    -string[] _buildFilePatterns$
    -string[] _skippedFolders$
    +DirectoryBuildProps_TargetFramework_IsNet11() void
    +ProjectFiles_TargetFramework_IsNotOverridden() void
    +BuildFiles_LangVersion_IsNotSet() void
    +FileBasedApps_FrameworkAndLangVersion_AreNotSet() void
    +IsSiblingFileName(string target)$ bool
    +GlobalJson_SdkMajor_MatchesTargetFramework() void
    +TestAssembly_TargetFrameworkName_IsNet11() void
    +BuildFiles(string repositoryRoot)$ IEnumerable<string>
}

```

<div id="UiRestyleTests-class-diagram"></div>

##### `UiRestyleTests` class diagram

```mermaid
classDiagram
class UiRestyleTests{
    -string RepositoryRoot$
    +TheoryData<string> RazorFiles$
    +TheoryData<string> RazorFilesExceptThePaletteMenu$
    +RazorFile_Markup_DoesNotUseGrayOrBlueUtilityClasses(string repositoryRelativePath) void
    +RazorFile_Markup_DoesNotUseSlateSurfaceClassesExceptThePaletteMenu(string repositoryRelativePath) void
    +RazorFile_Markup_DoesNotUseSlateTextTooFaintForItsTheme(string repositoryRelativePath) void
    +RazorFile_ClassStringsWithTheAccentFocusRing_AlsoCarryItsDarkCounterpart(string repositoryRelativePath) void
    +RazorFile_ClassStringsWithLightSlateText_AlsoCarryADarkTextClass(string repositoryRelativePath) void
    +DarkTextClassPattern_HoverDarkTextWhite_IsNotTreatedAsARestingDarkTextClass() void
    +DarkTextClassPattern_PlainDarkTextWhite_IsTreatedAsARestingDarkTextClass() void
    +SlateTextClassPattern_DarkDataOpenBracketVariant_CapturesDarkInTheVariantChain() void
    +EnclosingString(string markup, int index)$ string
    +ReadMarkup(string repositoryRelativePath)$ string
    +FindRazorFiles()$ IEnumerable<string>
    +IsTooFaintForItsTheme(string variants, int shade, bool hasOpacity)$ bool
    +SlateSurfaceClassPattern()$ Regex
    +SlateTextClassPattern()$ Regex
    +DarkTextClassPattern()$ Regex
}

```

<div id="UiTests-class-diagram"></div>

##### `UiTests` class diagram

```mermaid
classDiagram
class UiTests{
    +UiAssembly_ReferencedAssemblies_HasNoProjectReferenceOtherThanDomainAndServiceDefaults() void
    +UiAssembly_FeatureSlices_IncludeHomeWithNoCrossSliceDependencies() void
    +UiAssembly_FeatureSlices_IncludePalettesWithNoCrossSliceDependencies() void
    +UiAssembly_Auth0Sdk_IsOnlyDependedOnByTheAuthenticationSlice() void
    +UiAssembly_SharedComponents_DependOnNoFeatureSlice() void
    +UiAssembly_Security_DependsOnNoFeatureSlice() void
}

```

<div id="WindowsPathTests-class-diagram"></div>

##### `WindowsPathTests` class diagram

```mermaid
classDiagram
class WindowsPathTests{
    -string RepositoryRoot$
    +TrackedPaths_EveryPath_CanBeCheckedOutOnWindows() void
    +TrackedPaths()$ string[]
}

```

<div id="ResultTests-class-diagram"></div>

##### `ResultTests` class diagram

```mermaid
classDiagram
class ResultTests{
    -string ErrorMessage$
    -object s_details$
    +Ok_NoValue_ReturnsSuccessWithoutError() void
    +OkOfT_Value_ReturnsSuccessWithValue() void
    +Fail_Message_ReturnsFailureWithMessageAndNoCode() void
    +Fail_MessageAndCode_ReturnsFailureWithCode(ResultErrorCode code) void
    +Fail_MessageCodeAndDetails_ReturnsFailureWithDetails() void
    +FailOfT_Message_ReturnsFailureWithDefaultValue() void
    +FailOfT_MessageAndCode_ReturnsFailureWithCode() void
    +FailOfT_MessageCodeAndDetails_ReturnsFailureWithDetails() void
    +TypedFail_Message_ReturnsFailureWithMessageAndNoCode() void
    +TypedFail_MessageAndCode_ReturnsFailureWithCode() void
    +TypedFail_MessageCodeAndDetails_ReturnsFailureWithDetails() void
    +FromValue_NonNullValue_ReturnsSuccessWithValue() void
    +TypedFromValue_NonNullValue_ReturnsSuccessWithValue() void
    +ImplicitConversion_NonNullValue_ReturnsSuccessWithValue() void
    +ImplicitConversion_NullValue_ReturnsFailure() void
    +FromValue_NullValue_ReturnsSameFailureMessageAsTypedFromValue() void
    +FromValue_NullValue_ReturnsValidationFailure(string factory) void
    +ResultOfT_PublicSurface_HasNoImplicitConversionToValue() void
}

```

<div id="ApplicationConstantsTests-class-diagram"></div>

##### `ApplicationConstantsTests` class diagram

```mermaid
classDiagram
class ApplicationConstantsTests{
    +ApplicationConstants_Member_HasExpectedValue(string actual, string expected) void
}

```

<div id="BackfillBlogPostsParityTests-class-diagram"></div>

##### `BackfillBlogPostsParityTests` class diagram

```mermaid
classDiagram
class BackfillBlogPostsParityTests{
}

```

<div id="CheckCentralPinsParityTests-class-diagram"></div>

##### `CheckCentralPinsParityTests` class diagram

```mermaid
classDiagram
class CheckCentralPinsParityTests{
}

```

<div id="DetectChangesParityTests-class-diagram"></div>

##### `DetectChangesParityTests` class diagram

```mermaid
classDiagram
class DetectChangesParityTests{
}

```

<div id="DiscoverTestsParityTests-class-diagram"></div>

##### `DiscoverTestsParityTests` class diagram

```mermaid
classDiagram
class DiscoverTestsParityTests{
}

```

<div id="DraftReleaseParityTests-class-diagram"></div>

##### `DraftReleaseParityTests` class diagram

```mermaid
classDiagram
class DraftReleaseParityTests{
}

```

<div id="LoadTestEnvParityTests-class-diagram"></div>

##### `LoadTestEnvParityTests` class diagram

```mermaid
classDiagram
class LoadTestEnvParityTests{
}

```

<div id="ParityCaseNumberTests-class-diagram"></div>

##### `ParityCaseNumberTests` class diagram

```mermaid
classDiagram
class ParityCaseNumberTests{
    +TheoryData<string> Scripts$
    +Cases_EachNumber_IsUsedOnce(string script) void
}

```

<div id="PostClaudeReviewParityTests-class-diagram"></div>

##### `PostClaudeReviewParityTests` class diagram

```mermaid
classDiagram
class PostClaudeReviewParityTests{
}

```

<div id="ReleasePostParityTests-class-diagram"></div>

##### `ReleasePostParityTests` class diagram

```mermaid
classDiagram
class ReleasePostParityTests{
}

```

<div id="ReleaseQueueParityTests-class-diagram"></div>

##### `ReleaseQueueParityTests` class diagram

```mermaid
classDiagram
class ReleaseQueueParityTests{
}

```

<div id="SecurityAuditParityTests-class-diagram"></div>

##### `SecurityAuditParityTests` class diagram

```mermaid
classDiagram
class SecurityAuditParityTests{
}

```

<div id="Repo-class-diagram"></div>

##### `Repo` class diagram

```mermaid
classDiagram
class Repo{
    -string Root$
    +Path(params string[] parts)$ string
    +Project(params string[] parts)$ string
    +Cases(params string[] parts)$ string
}

```

<div id="ScriptParityTests-class-diagram"></div>

##### `ScriptParityTests` class diagram

```mermaid
classDiagram
class ScriptParityTests{
}

```

<div id="ParityCase-class-diagram"></div>

##### `ParityCase` class diagram

```mermaid
classDiagram
class ParityCase{
    +string Script
    +string Name
    +string Dir
    +IReadOnlyList<string> Args
    +int ExpectedCode
    +IReadOnlyList<string> ExpectedStderr
    +byte[] Stdin
    +.ctor(string script, string name) ParityCase
    +Path(string file) string
    +Has(string file) bool
    +Names(string script)$ IEnumerable<string>
    +Load(string script, string name)$ ParityCase
    +Environment() IEnumerable<KeyValuePair<string, string>>
    +ReadLines(string file) List<string>
    +VariableName()$ Regex
    +Assignment()$ Regex
    +Check() void
}

```

<div id="ParityRun-class-diagram"></div>

##### `ParityRun` class diagram

```mermaid
classDiagram
class ParityRun{
    -TimeSpan Timeout$
    -string[] DroppedPrefixes$
    -string[] DroppedNames$
    -Dictionary<string, string> GitIdentity$
    +GitEnvironment(string runRoot)$ Dictionary<string, string>
    +Isolated()$ Dictionary<string, string>
    +SearchPath(string bin)$ string
    +ProblemsAsync(ParityCase @case, CancellationToken cancellation)$ Task<List<string>>
    +RunAsync(ParityCase @case, string entry, string tmp, CancellationToken cancellation)$ Task<List<string>>
    +SetupAsync(ParityCase @case, string script, string folder, string scratch, string bin, Dictionary<string, string> git, CancellationToken cancellation)$ Task
    +TreeProblemsAsync(string? expected, string cwd, string tmp, CancellationToken cancellation)$ Task<List<string>>
    +DiffAsync(string expected, byte[] actual, string tmp, CancellationToken cancellation)$ Task<string>
    +Must(Task<Ran> running, string what)$ Task
}

```

<div id="Ran-class-diagram"></div>

##### `Ran` class diagram

```mermaid
classDiagram
IEquatable~Ran~ <|-- Ran : implements
class Ran{
    +int? Code
    +byte[] Stdout
    +byte[] Stderr
    +bool TimedOut
    +string StdoutText
    +string StderrText
    +.ctor(int? Code, byte[] Stdout, byte[] Stderr) Ran
}

```

<div id="ScriptBuilds-class-diagram"></div>

##### `ScriptBuilds` class diagram

```mermaid
classDiagram
class ScriptBuilds{
    -ConcurrentDictionary<string, Lazy<Task<string>>> Builds$
    -string Dotnet$
    +EntryAsync(string script)$ Task<string>
    +BuildAsync(string script)$ Task<string>
    +BuildEnvironment()$ Dictionary<string, string>
    +FindDotnet()$ string
}

```

<div id="StderrPatterns-class-diagram"></div>

##### `StderrPatterns` class diagram

```mermaid
classDiagram
class StderrPatterns{
    -string AnyLines$
    +Lines(string text)$ List<string>
    +Problems(IReadOnlyList<string> patterns, string stderr)$ List<string>
    +Fits(List<Regex?> patterns, List<string> lines)$ bool
}

```

<div id="StderrPatternsTests-class-diagram"></div>

##### `StderrPatternsTests` class diagram

```mermaid
classDiagram
class StderrPatternsTests{
    +Lines_Text_SplitsItAsMapfileDoes(string text, int count) void
    +Problems_EachLineMatchesItsPattern_ReturnsNone() void
    +Problems_ExtraLine_ReportsTheLineCount() void
    +Problems_LineThatDoesNotMatch_NamesTheLineAndItsPattern() void
    +Problems_EllipsisLine_MatchesAnyNumberOfLines(string stderr) void
    +Problems_EllipsisBeforeALastPattern_BacktracksToFindIt() void
    +Problems_EllipsisWithAMissingLastPattern_ReportsTheMismatch() void
}

```

<div id="Tool-class-diagram"></div>

##### `Tool` class diagram

```mermaid
classDiagram
class Tool{
    -string[] InheritedPrefixes$
    +CleanEnvironment()$ Dictionary<string, string>
    +RunAsync(string file, IEnumerable<string> args, string cwd, IReadOnlyDictionary<string, string>? environment = null, byte[]? stdin = null, TimeSpan? timeout = null, CancellationToken cancellation = null)$ Task<Ran>
    +Which(string command)$ string?
}

```

<div id="-class-diagram"></div>

##### `` class diagram

```mermaid
classDiagram
IEquatable~~ <|--  : implements
class {
}

```

<div id="Arguments-class-diagram"></div>

##### `Arguments` class diagram

```mermaid
classDiagram
class Arguments{
}

```

<div id="BackfillBlogPosts-class-diagram"></div>

##### `BackfillBlogPosts` class diagram

```mermaid
classDiagram
class BackfillBlogPosts{
    -int WaitAttempts$
    -int WaitDelay$
    -string Usage$
    +IsDigit(string text)$ bool
    +ParsePrNumbers(string? text)$ HashSet<BigInteger>?
    +ListedReleasesOf(IReleaseGitHub gh, ISet<BigInteger>? waitFor, TextWriter log, int attempts = null, int delay = null, Action<int>? sleep = null)$ List<JsonNode?>
    +HasPost(string blogDir, BigInteger prNumber)$ bool
    +SelectReleases(IEnumerable<JsonNode?> releases, string blogDir, TextWriter log, bool regenerate = false, ISet<BigInteger>? only = null)$ List<(BigInteger Pr, string Tag)>
    +Run(string repository, IReleaseGitHub gh, string root = ".", bool regenerate = false, ISet<BigInteger>? only = null, string? apiKey = null, string model = null, UrlOpen? urlopen = null, ISet<BigInteger>? waitFor = null, Action<int>? sleep = null, TextWriter? log = null)$ List<BigInteger>
    +Command(IEnumerable<string> args, TextWriter stdout, TextWriter stderr, Action<Inputs>? run = null, Func<string, string?>? getenv = null)$ int
}

```

<div id="BlogPost-class-diagram"></div>

##### `BlogPost` class diagram

```mermaid
classDiagram
IEquatable~BlogPost~ <|-- BlogPost : implements
class BlogPost{
    +string File
    +string Pr
    +string Title
    +string Date
    +string Tag
    +string Excerpt
    +.ctor(string File, string Pr, string Title, string Date, string Tag, string Excerpt = "") BlogPost
}

```

<div id="Budget-class-diagram"></div>

##### `Budget` class diagram

```mermaid
classDiagram
class Budget{
    -Dictionary<string, long> totals
    -Dictionary<string, long> Left
    +.ctor(Caps caps) Budget
    +Spend(string kind, long amount) void
}

```

<div id="CalledProcessError-class-diagram"></div>

##### `CalledProcessError` class diagram

```mermaid
classDiagram
class CalledProcessError{
}

```

<div id="CentralPins-class-diagram"></div>

##### `CentralPins` class diagram

```mermaid
classDiagram
class CentralPins{
}

```

<div id="CodeBlock-class-diagram"></div>

##### `CodeBlock` class diagram

```mermaid
classDiagram
class CodeBlock{
    -string Kind
    -string Info
    -int Indent
    -bool Nested
    -bool Joins
    +List<>(int , Lines ) required
    +List<>(string , Content ) required
}

```

<div id="Container-class-diagram"></div>

##### `Container` class diagram

```mermaid
classDiagram
class Container{
    -bool Quote
    -int Width
    -bool HasContent
}

```

<div id="Exhausted-class-diagram"></div>

##### `Exhausted` class diagram

```mermaid
classDiagram
class Exhausted{
}

```

<div id="Findings-class-diagram"></div>

##### `Findings` class diagram

```mermaid
classDiagram
IEquatable~Findings~ <|-- Findings : implements
class Findings{
    +bool Transitive
    +List<(string Path, string Name)> Unreferenced
    +List<string> Unreadable
    +List<Problem> Problems
    +List<(string Where, string Value)> UnreadSettings
    +.ctor(bool Transitive, List<(string Path, string Name)> Unreferenced, List<string> Unreadable, List<Problem> Problems, List<(string Where, string Value)> UnreadSettings) Findings
}

```

<div id="GhIssues-class-diagram"></div>

##### `GhIssues` class diagram

```mermaid
classDiagram
class GhIssues{
}

```

<div id="GitHub-class-diagram"></div>

##### `GitHub` class diagram

```mermaid
classDiagram
class GitHub{
}

```

<div id="Html-class-diagram"></div>

##### `Html` class diagram

```mermaid
classDiagram
class Html{
    -Regex CharRef$
    -Dictionary<int, string> InvalidCharRefs$
    +Escape(string text)$ string
    +InvalidCodePoint(int value)$ bool
    +Unescape(string text)$ string
}

```

<div id="ReleasePost.HtmlEnd-class-diagram"></div>

##### `ReleasePost.HtmlEnd` class diagram

```mermaid
classDiagram
class HtmlEnd{
}

```

<div id="InlineItem-class-diagram"></div>

##### `InlineItem` class diagram

```mermaid
classDiagram
class InlineItem{
}

```

<div id="InlineKind-class-diagram"></div>

##### `InlineKind` class diagram

```mermaid
classDiagram
class InlineKind{
    -Span$
    -Comment$
    -AngleDestination$
    -BareDestination$
    -DefinitionText$
}

```

<div id="BackfillBlogPosts.Inputs-class-diagram"></div>

##### `BackfillBlogPosts.Inputs` class diagram

```mermaid
classDiagram
IEquatable~Inputs~ <|-- Inputs : implements
class Inputs{
    +string Repository
    +bool Regenerate
    +ISet<BigInteger>? Only
    +string? ApiKey
    +string Model
    +ISet<BigInteger>? WaitFor
    +.ctor(string Repository, bool Regenerate, ISet<BigInteger>? Only, string? ApiKey, string Model, ISet<BigInteger>? WaitFor) Inputs
}

```

<div id="MalformedFindings-class-diagram"></div>

##### `MalformedFindings` class diagram

```mermaid
classDiagram
class MalformedFindings{
}

```

<div id="MarkdownHeading-class-diagram"></div>

##### `MarkdownHeading` class diagram

```mermaid
classDiagram
class MarkdownHeading{
}

```

<div id="ParagraphText-class-diagram"></div>

##### `ParagraphText` class diagram

```mermaid
classDiagram
class ParagraphText{
    -List<int> textStarts
    -List<int> keptStarts
    -Dictionary<string, int> closes
    -string kept
    +.ctor(string text, int start, int end, IReadOnlyList<int> prefixes, int line) ParagraphText
    +Html(int start) int?
}

```

<div id="PostClaudeReview-class-diagram"></div>

##### `PostClaudeReview` class diagram

```mermaid
classDiagram
class PostClaudeReview{
    -string Marker$
    -string OffDiffMarker$
    -string CredentialPattern$
    -Regex Credential$
    -string Redacted$
    -int MaxTokenRun$
    -string TokenChainPattern$
    -Regex TokenChain$
    -string CredentialStartPattern$
    -Regex CredentialStart$
    -int MaxPath$
    -string Space$
    -Regex SuggestionFence$
    -Regex OneLineSuggestion$
    -string[] Severities$
    -string ChangesRecommended$
    -string NoChangesRecommended$
    -string OffDiffHeader$
    -Dictionary<string, string> BadgeColours$
    -int MaxTitle$
    -int MaxBody$
    -int MaxEffort$
    -string WhatChangedCut$
    -string ExtrasCut$
    -string BlankFillers$
    -Regex BoldTitle$
    -string Prog$
    +RedactCredentials(string text)$ (string Text, int Count)
    +RedactPath(string path)$ (string Text, int Count)
    +ParseFindings(string text)$ (Report Report, List<Finding> Findings)
    +IsStrings(JsonElement value)$ bool
    +Strings(JsonElement value)$ List<string>
    +DiffLines(IEnumerable<JsonElement> files)$ Dictionary<string, HashSet<BigInteger>>
    +Truthy(JsonElement value)$ bool
    +HunkStart(string row)$ BigInteger?
    +Redact(Report report, List<Finding> findings)$ (Report Report, List<Finding> Findings, int Count)
    +DefuseSuggestions(string body)$ string
    +SuggestionLineIsSafe(string fence, string line)$ bool
    +CodePoints(string text)$ IEnumerable<(string Text, UnicodeCategory Category)>
    +VetSuggestions(string body)$ string
    +Badge(string? severity)$ string
    +TitleOf(string body)$ string
    +Split(string text)$ List<string>
    +RStrip(string text)$ string
    +BySeverity<T>(IEnumerable<T> items, Func<T, string?> severity)$ List<T>
    +EscapeLinkText(string text)$ string
    +Cell(string text)$ string
    +Bullets(IEnumerable<string> items)$ string
    +WhatChanged(Report report)$ string
    +PlaceFindings(IEnumerable<Finding> findings, Dictionary<string, HashSet<BigInteger>> commentable, Func<string, int?>? lineCount = null)$ (List<(Finding Finding, Comment Comment)> Threads, List<string> OffDiff)
    +RenderBody(Report report, List<Finding> findings, List<(Finding Finding, Comment Comment)> threads, List<string> offDiff, string? effort = null, IReadOnlyList<string>? notes = null, IReadOnlyList<string?>? links = null)$ string
    +BuildReview(Report report, List<Finding> findings, Dictionary<string, HashSet<BigInteger>> commentable, string head, Func<string, int?>? lineCount = null, string? effort = null, IReadOnlyList<string>? notes = null)$ (Review Review, Func<IReadOnlyList<string?>, string> Linked)
    +ThreadLinks(IReadOnlyList<Comment> comments, IReadOnlyList<JsonElement> posted)$ List<string?>
    +Quote(string path)$ string
    +Run(IReadOnlyList<string> args, Func<string, string?> env, TextWriter stdout, TextWriter stderr, Func<string, GitHub>? github = null)$ int
}

```

<div id="Problem-class-diagram"></div>

##### `Problem` class diagram

```mermaid
classDiagram
class Problem{
}

```

<div id="Py-class-diagram"></div>

##### `Py` class diagram

```mermaid
classDiagram
class Py{
    -Comparer<string> Order$
    -Comparer<string> Order$
    +IsSpace(char c)$ bool
    +Len(string text)$ int
    +Head(string text, int count)$ string
    +CompareCodePoints(string a, string b)$ int
    +Strip(string text)$ string
    +SplitLines(string text)$ List<string>
    +Lower(string text)$ string
    +Int(string text)$ BigInteger?
    +Repr(string text)$ string
    +IsSpace(char c)$ bool
    +Len(string text)$ int
    +Head(string text, int count)$ string
    +CompareCodePoints(string a, string b)$ int
    +Strip(string text)$ string
    +SplitLines(string text)$ List<string>
    +Lower(string text)$ string
    +Int(string text)$ BigInteger?
    +Repr(string text)$ string
}

```

<div id="PyError-class-diagram"></div>

##### `PyError` class diagram

```mermaid
classDiagram
class PyError{
}

```

<div id="PyJson-class-diagram"></div>

##### `PyJson` class diagram

```mermaid
classDiagram
class PyJson{
    -JsonDocumentOptions Options$
    +Parse(string text)$ JsonElement
    +RefuseLongIntegers(JsonElement value)$ void
    +TryGet(JsonElement value, string key, out JsonElement found)$ bool
    +String(JsonElement value, string key)$ string?
    +IsIntegerText(string raw)$ bool
    +Integer(JsonElement value)$ BigInteger?
    +Iterate(JsonElement value)$ IEnumerable<JsonElement>
    +Keys(JsonElement value)$ IEnumerable<string>
    +AsJson(string text)$ JsonElement
    +TypeName(JsonElement value)$ string
    +Str(JsonElement value)$ string
    +Repr(JsonElement value)$ string
    +FloatRepr(double number)$ string
}

```

<div id="PyPath-class-diagram"></div>

##### `PyPath` class diagram

```mermaid
classDiagram
class PyPath{
    -Comparer<string> Order$
    +Resolve(string path)$ string
}

```

<div id="Ran-class-diagram"></div>

##### `Ran` class diagram

```mermaid
classDiagram
class Ran{
}

```

<div id="Refused-class-diagram"></div>

##### `Refused` class diagram

```mermaid
classDiagram
class Refused{
}

```

<div id="ReleaseEntry-class-diagram"></div>

##### `ReleaseEntry` class diagram

```mermaid
classDiagram
class ReleaseEntry{
    -string Tag
    -string Date
    -string Pr
    -string Title
    -string? Name
    -string Url
    -string PostUrl
}

```

<div id="ReleasePost-class-diagram"></div>

##### `ReleasePost` class diagram

```mermaid
classDiagram
class ReleasePost{
    -string DefaultModel$
    -string AnthropicUrl$
    -int ApiTimeoutSeconds$
    -int DiffLimit$
    -int TableSize$
    -HashSet<string> NoSummaryAuthors$
    -string[] Areas$
    -string OtherArea$
    -HashSet<string> DiffExcludedNames$
    -HashSet<string> DiffExcludedPaths$
    -string[] DiffExcludedPrefixes$
    -UTF8Encoding Utf8$
    -string PyS$
    -string PyNS$
    -string AS$
    -string PyW$
    -Regex LineEnding$
    -Regex DefinitionLikeSubject$
    -Regex PlainName$
    -string EmailPinFile$
    -string RemovedEmail$
    -Regex PinEmailDefinition$
    -Regex AtxHeading$
    -Regex Fence$
    -Regex SetextUnderline$
    -Regex ThematicBreak$
    -Regex IndentedCode$
    -HtmlEnd Blank$
    +Regex? Pattern
    +R(string pattern, RegexOptions options = null)$ Regex
    +At(string pattern, RegexOptions options = null)$ Regex
    +Whole(string pattern, RegexOptions options = null)$ Regex
    +Match(Regex regex, string text, int pos = 0)$ Match?
    +Match(Regex regex, string text, int pos, int end)$ Match?
    +NoCase(string pattern)$ string
    +Unicode(string pattern)$ string
    +Log(TextWriter log, string message)$ void
    +From(string text, int start)$ string
    +Cut(string text, int start, int end)$ string
    +PyLower(string text)$ string
    +PySplit(string text)$ List<string>
    +IsAlnumAt(string text, int pos, out int width)$ bool
    +IsAlnum(int codePoint)$ bool
    +CodePoints(string text)$ IEnumerable<int>
    +ParseInt(string digits)$ BigInteger
    +Universal(string text)$ string
    +ReadText(string path)$ string
    +WriteText(string path, string text)$ void
    +Exists(string path)$ bool
    +PathText(string path)$ string
    +Join(string folder, string name)$ string
    +Get(JsonNode? node, string key)$ JsonNode?
    +Text(JsonNode? node)$ string?
    +Str(JsonNode? node)$ string
    +Slugify(string title)$ string
    +VersionKey(string? tag)$ (BigInteger, BigInteger, BigInteger)
    +CommitSubject(JsonNode? commit)$ string
    +RenderCommits(IEnumerable<JsonNode?> commits)$ string
    +CodeName(string name)$ string
    +AreaOf(string path)$ string
    +FileName(JsonNode? file)$ string
    +RenderFiles(IReadOnlyList<JsonNode?> files)$ string
    +IsExcludedFromDiff(string path)$ bool
    +BuildDiff(IEnumerable<JsonNode?> files, int limit = null)$ string
    +BuildPrompt(JsonNode? pr, IEnumerable<JsonNode?> commits, string diff)$ string
    +Open(SummaryRequest request, int timeout)$ byte[]
    +RequestSummary(string apiKey, string model, string prompt, UrlOpen? urlopen = null, TextWriter? log = null)$ string?
    +IsLocalPart(char c)$ bool
    +EmailPattern(string pinSource)$ Regex
    +RedactEmails(string text, Regex pattern, out int count)$ string
    +RedactSummary(string? summary, string root, TextWriter log, string? repoUrl = null)$ string?
    +SummaryReadings(string post)$ IEnumerable<string>
    +SectionReadings(string post)$ IEnumerable<string>
    +SummaryAsWritten(string summary, string? root = null, string? repoUrl = null)$ string
    +SummarySection(string summary)$ string
    +WriteBody(IEnumerable<string> sections, string? root, string? repoUrl)$ string
}

```

<div id="ReleaseQueue-class-diagram"></div>

##### `ReleaseQueue` class diagram

```mermaid
classDiagram
class ReleaseQueue{
    -int PageSize$
    -string SkipMarker$
    -string Dependabot$
    -string Usage$
    -int ShaReads$
    -TimeSpan ShaWait$
    +IsReleaseTag(string tag)$ bool
    +Number(JsonNode? pr)$ BigInteger
    +CutoffRelease(IEnumerable<JsonNode?> releases)$ (string? Tag, BigInteger? Pr)
    +MainHistoryOrder()$ Dictionary<string, int>
    +TagContains(string tag, string sha)$ bool
    +AuthorOf(JsonNode? pr)$ string?
    +Owed(JsonNode? pr, ISet<BigInteger> released, Func<string, bool> inCutoff)$ bool
    +Queue(IEnumerable<JsonNode?> pulls, ISet<BigInteger> released, Func<string, bool> inCutoff, bool hasCutoff, BigInteger? trigger = null, JsonNode? triggerPull = null, IReadOnlyDictionary<string, int>? mainOrder = null)$ List<BigInteger>
    +ListText(IEnumerable<BigInteger> numbers)$ string
    +TriggerOf(IQueueGitHub github, string sha, TextWriter stderr, Action<TimeSpan> wait)$ BigInteger?
    +OneLine(string text)$ string
    +IsSha(string text)$ bool
    +Run(IEnumerable<string> args, TextWriter stdout, TextWriter stderr, Func<string, IQueueGitHub>? gh = null, Func<string, string, bool>? contains = null, IReadOnlyDictionary<string, int>? mainOrder = null, Action<TimeSpan>? wait = null)$ int
}

```

<div id="Repo-class-diagram"></div>

##### `Repo` class diagram

```mermaid
classDiagram
class Repo{
    -string Root$
    +Path(params string[] parts)$ string
    +Workflow(string name)$ string
}

```

<div id="Script-class-diagram"></div>

##### `Script` class diagram

```mermaid
classDiagram
class Script{
    +Run(Func<TextWriter, TextWriter, int> main)$ int
    +Run(Func<TextWriter, TextWriter, int> main, TextWriter stdout, TextWriter stderr)$ int
    +Write(TextWriter writer, string text)$ void
    +Which(string name, string? path)$ string
    +Capture(IReadOnlyList<string> argv, string? cwd = null)$ Ran
    +CheckOutput(IReadOnlyList<string> argv, string? cwd = null)$ byte[]
    +Run(Func<TextWriter, TextWriter, int> main)$ int
    +Run(Func<TextWriter, TextWriter, int> main, TextWriter stdout, TextWriter stderr)$ int
    +Write(TextWriter writer, string text)$ void
    +Which(string name, string? path)$ string
    +Capture(IReadOnlyList<string> argv, string? cwd = null)$ Ran
    +CheckOutput(IReadOnlyList<string> argv, string? cwd = null)$ byte[]
}

```

<div id="SecurityAudit-class-diagram"></div>

##### `SecurityAudit` class diagram

```mermaid
classDiagram
class SecurityAudit{
    -string IssueTitle$
    -string Label$
    -string Creator$
    -int MaxBody$
    -int MaxLines$
    -int MaxValue$
    -string Usage$
    -string[] ForkPolicies$
    -string[] AllowedActions$
    -string[] AlertsThresholds$
    -string[] SecurityAlertsThresholds$
    -Regex OwnerAndName$
    -string[] DependabotReasons$
    -string[] CodeScanningReasons$
    +Text(JsonNode? node, string key)$ string?
    +Number(JsonNode? node, string key)$ long?
    +Flag(JsonNode? node, string key)$ bool?
    +Json(bool? flag)$ string
    +Field(JsonNode? node, params string[] keys)$ JsonNode?
    +Items(JsonNode? node)$ List<JsonNode?>
    +Strings(JsonNode? node)$ List<string>
    +Code(string? value)$ string
    +Unread(string what, ApiResponse response, string permission)$ string
    +Count(int count, string one, string many)$ string
    +Site(string repository)$ string?
    +Link(string? site, string page)$ string
    +NoToken()$ List<AuditSection>
    +Audit(IAuditGitHub gh, JsonNode baseline, string repository)$ List<AuditSection>
    +Alerts(IAuditGitHub gh, string title, string kind, string dismissedStates, string[] reasons, string permission, string? site, JsonNode? allowed)$ AuditSection
    +SecretScanning(IAuditGitHub gh, JsonNode baseline)$ AuditSection
    +Branch(IAuditGitHub gh, JsonNode baseline, string branch)$ AuditSection
    +RulesOnBranch(List<JsonNode?> rules, JsonNode? want, string branch, List<string> state, List<string> findings)$ void
    +Threshold(List<JsonNode?> tools, string? name, string key, string[] ranks, string? wanted, string branch, List<string> findings)$ void
    +Actions(IAuditGitHub gh, JsonNode? want)$ AuditSection
    +Environments(IAuditGitHub gh, ApiResponse environments, JsonNode? want)$ AuditSection
    +KeysAndHooks(IAuditGitHub gh, JsonNode baseline, string? site)$ AuditSection
    +SecretNames(IAuditGitHub gh, JsonNode? want, ApiResponse environments)$ AuditSection
    +Report(string repository, IReadOnlyList<AuditSection> sections)$ string
    +Lines(StringBuilder text, List<string> lines)$ void
    +Track(IIssueGitHub gh, string repository, IReadOnlyList<AuditSection> sections, string runUrl)$ string
    +Results(string repository, IReadOnlyList<AuditSection> sections)$ JsonObject
}

```

<div id="SummaryRequest-class-diagram"></div>

##### `SummaryRequest` class diagram

```mermaid
classDiagram
IEquatable~SummaryRequest~ <|-- SummaryRequest : implements
class SummaryRequest{
    +string Url
    +IReadOnlyDictionary<string, string> Headers
    +byte[] Data
    +.ctor(string Url, IReadOnlyDictionary<string, string> Headers, byte[] Data) SummaryRequest
}

```

<div id="SurrogateEscape-class-diagram"></div>

##### `SurrogateEscape` class diagram

```mermaid
classDiagram
class SurrogateEscape{
    +Decode(ReadOnlySpan<byte> bytes)$ string
    +Encode(string text)$ byte[]
    +Decode(ReadOnlySpan<byte> bytes)$ string
    +Encode(string text)$ byte[]
}

```

<div id="UnknownMergeOrder-class-diagram"></div>

##### `UnknownMergeOrder` class diagram

```mermaid
classDiagram
class UnknownMergeOrder{
}

```

<div id="UrlOpen-class-diagram"></div>

##### `UrlOpen` class diagram

```mermaid
classDiagram
class UrlOpen{
}

```

<div id="Values-class-diagram"></div>

##### `Values` class diagram

```mermaid
classDiagram
IEquatable~Values~ <|-- Values : implements
class Values{
    +Dictionary<string, HashSet<string>> Found
    +Dictionary<string, int> Widest
    +.ctor(Dictionary<string, HashSet<string>> Found, Dictionary<string, int> Widest) Values
}

```

<div id="-class-diagram"></div>

##### `` class diagram

```mermaid
classDiagram
IEquatable~~ <|--  : implements
class {
}

```

<div id="ApiResponse-class-diagram"></div>

##### `ApiResponse` class diagram

```mermaid
classDiagram
class ApiResponse{
}

```

<div id="Arguments-class-diagram"></div>

##### `Arguments` class diagram

```mermaid
classDiagram
class Arguments{
}

```

<div id="AuditSection-class-diagram"></div>

##### `AuditSection` class diagram

```mermaid
classDiagram
IEquatable~AuditSection~ <|-- AuditSection : implements
class AuditSection{
    +string Title
    +List<string> State
    +List<string> Findings
    +.ctor(string Title, List<string> State, List<string> Findings) AuditSection
}

```

<div id="Caps-class-diagram"></div>

##### `Caps` class diagram

```mermaid
classDiagram
IEquatable~Caps~ <|-- Caps : implements
class Caps{
    +int MaxBytes
    +long MaxTotalBytes
    +int MaxGlobalJsonBytes
    +int MaxGlobalJsonFiles
    +int MaxDepth
    +long MaxNodes
    +int MaxExpansions
    +long MaxTotalExpansions
    +int MaxValue
    +int MaxId
    +long MaxIds
    +long MaxFiles
    +int MaxShown
    +int MaxPrinted
}

```

<div id="DetectChanges-class-diagram"></div>

##### `DetectChanges` class diagram

```mermaid
classDiagram
class DetectChanges{
    -string Usage$
    +IsDoc(string path)$ bool
    +ChangedPaths(string @base, string head = "HEAD", string? cwd = null)$ List<string>
    +FirstCodePath(IEnumerable<string> paths)$ string?
    +ForLog(string path)$ string
    +IsCodeChange(IReadOnlyCollection<string> paths)$ bool
    +IsActionsBump(IReadOnlyCollection<string> paths, string author, string headRef)$ bool
    +Run(IEnumerable<string> args, TextWriter stdout, TextWriter stderr, string? cwd = null)$ int
}

```

<div id="DiscoverTests-class-diagram"></div>

##### `DiscoverTests` class diagram

```mermaid
classDiagram
class DiscoverTests{
    -string Usage$
    -Regex ImportsParentProps$
    -Regex NameMethod$
    -Regex NameComparison$
    -string UsesTestEnvProperty$
    +ConditionHolds(string condition, string name)$ bool?
    +LocalName(XElement element)$ string
    +Text(XElement element)$ string
    +HasUnresolvedOperand(string condition)$ bool
    +Applies(XElement element, string name, string property, string path, TextWriter log)$ bool
    +ReadText(string path, bool sig = false)$ string
    +DeclaredIsTestProject(string path, string name, TextWriter log)$ bool?
    +Declared(string path, string name, string property, TextWriter log)$ bool?
    +NearestProps(string folder, string root)$ string?
    +Stem(string name)$ string
    +IsTestProject(string csproj, string root, TextWriter log)$ bool
    +Resolves(string csproj, string root, string property, TextWriter log)$ bool
    +Entry(string csproj, string root, TextWriter log)$ MatrixEntry
    +Csprojs(string folder)$ IEnumerable<string>
    +<MatrixEntry> Entries) DiscoverTests.Discover(string root, TextWriter log)$ (List<string>
    +Matrix(IEnumerable<MatrixEntry> entries)$ string
    +Run(IEnumerable<string> args, TextWriter stdout, TextWriter stderr)$ int
}

```

<div id="DraftRelease-class-diagram"></div>

##### `DraftRelease` class diagram

```mermaid
classDiagram
class DraftRelease{
    -string Usage$
    -string Marker$
    +NamedPrs(string? body)$ List<BigInteger>
    +PublishBody(string? body, BigInteger prNumber, string notes)$ string
    +Str(BigInteger number)$ string
    +Run(IEnumerable<string> args, Func<string> stdin, TextWriter stdout, TextWriter stderr)$ int
}

```

<div id="Entry-class-diagram"></div>

##### `Entry` class diagram

```mermaid
classDiagram
class Entry{
}

```

<div id="Files-class-diagram"></div>

##### `Files` class diagram

```mermaid
classDiagram
class Files{
    +List(string folder) List<Entry>
    +LStat(string path) Stat
    +Open(string path) SafeFileHandle
    +TypeOf(SafeFileHandle handle) FileHandleType
    +Read(SafeFileHandle handle, int count) byte[]
    +SortedValues(IEnumerable<string> values) List<string>
    +StrError(Exception error)$ string
    +OpenFile(string path, int flags)$ int
}

```

<div id="GhAudit-class-diagram"></div>

##### `GhAudit` class diagram

```mermaid
classDiagram
class GhAudit{
}

```

<div id="HtmlEntities-class-diagram"></div>

##### `HtmlEntities` class diagram

```mermaid
classDiagram
class HtmlEntities{
    -FrozenDictionary<string, string> Html5$
    +Read(string table)$ FrozenDictionary<string, string>
}

```

<div id="IAuditGitHub-class-diagram"></div>

##### `IAuditGitHub` class diagram

```mermaid
classDiagram
class IAuditGitHub{
    +Get(string path, bool list = false)* ApiResponse
}

```

<div id="IIssueGitHub-class-diagram"></div>

##### `IIssueGitHub` class diagram

```mermaid
classDiagram
class IIssueGitHub{
    +FindOpenIssue(string title, string label, string creator)* long?
    +CreateIssue(string title, string body, string label)* long
    +EditIssue(long number, string body)* void
    +Comment(long number, string body)* void
    +CloseIssue(long number)* void
}

```

<div id="IQueueGitHub-class-diagram"></div>

##### `IQueueGitHub` class diagram

```mermaid
classDiagram
IReleaseGitHub <|-- IQueueGitHub : implements
class IQueueGitHub{
    +MergedPulls(string? since)* List<JsonNode?>
    +CommitPulls(string sha)* List<JsonNode?>
}

```

<div id="IReleaseGitHub-class-diagram"></div>

##### `IReleaseGitHub` class diagram

```mermaid
classDiagram
class IReleaseGitHub{
    +Pull(long number)* JsonNode?
    +PullTitle(BigInteger number)* string
    +Commits(long number)* List<JsonNode?>
    +Files(long number)* List<JsonNode?>
    +Releases()* List<JsonNode?>
}

```

<div id="ListedReleases-class-diagram"></div>

##### `ListedReleases` class diagram

```mermaid
classDiagram
class ListedReleases{
}

```

<div id="LoadTestEnv-class-diagram"></div>

##### `LoadTestEnv` class diagram

```mermaid
classDiagram
class LoadTestEnv{
    -string Usage$
    -Regex Name$
    +Parse(string text)$ List<(string Name, string Value)>
    +EscapeData(string value)$ string
    +Run(IEnumerable<string> args, TextWriter stdout, TextWriter stderr, Func<string, string?>? environ = null)$ int
}

```

<div id="MatrixEntry-class-diagram"></div>

##### `MatrixEntry` class diagram

```mermaid
classDiagram
IEquatable~MatrixEntry~ <|-- MatrixEntry : implements
class MatrixEntry{
    +string ProjectPath
    +string TestName
    +string TestId
    +bool BuildBeforeTest
    +bool NoBuild
    +bool RequiresPlaywright
    +string Verbosity
    +bool UsesTestEnv
    +.ctor(string ProjectPath, string TestName, string TestId, bool BuildBeforeTest, bool NoBuild, bool RequiresPlaywright, string Verbosity, bool UsesTestEnv = false) MatrixEntry
}

```

<div id="Node-class-diagram"></div>

##### `Node` class diagram

```mermaid
classDiagram
class Node{
}

```

<div id="OsError-class-diagram"></div>

##### `OsError` class diagram

```mermaid
classDiagram
class OsError{
}

```

<div id="OtherPrError-class-diagram"></div>

##### `OtherPrError` class diagram

```mermaid
classDiagram
class OtherPrError{
}

```

<div id="PrNumbersError-class-diagram"></div>

##### `PrNumbersError` class diagram

```mermaid
classDiagram
class PrNumbersError{
}

```

<div id="QueueGitHub-class-diagram"></div>

##### `QueueGitHub` class diagram

```mermaid
classDiagram
class QueueGitHub{
}

```

<div id="ReleaseGitHub-class-diagram"></div>

##### `ReleaseGitHub` class diagram

```mermaid
classDiagram
class ReleaseGitHub{
}

```

<div id="Stat-class-diagram"></div>

##### `Stat` class diagram

```mermaid
classDiagram
class Stat{
}

```

<div id="Comment-class-diagram"></div>

##### `Comment` class diagram

```mermaid
classDiagram
IEquatable~Comment~ <|-- Comment : implements
class Comment{
    +string Path
    +BigInteger Line
    +string Body
    +.ctor(string Path, BigInteger Line, string Body) Comment
}

```

<div id="FileRow-class-diagram"></div>

##### `FileRow` class diagram

```mermaid
classDiagram
IEquatable~FileRow~ <|-- FileRow : implements
class FileRow{
    +string Path
    +string Description
    +.ctor(string Path, string Description) FileRow
}

```

<div id="Finding-class-diagram"></div>

##### `Finding` class diagram

```mermaid
classDiagram
IEquatable~Finding~ <|-- Finding : implements
class Finding{
    +string Path
    +BigInteger Line
    +string Body
    +string? Severity
    +.ctor(string Path, BigInteger Line, string Body, string? Severity) Finding
}

```

<div id="Report-class-diagram"></div>

##### `Report` class diagram

```mermaid
classDiagram
IEquatable~Report~ <|-- Report : implements
class Report{
    +string? Summary
    +string? Overview
    +List<string>? Changes
    +List<FileRow>? Files
    +List<string>? Advisory
    +string? NotReviewed
    +.ctor(string? Summary = null, string? Overview = null, List<string>? Changes = null, List<FileRow>? Files = null, List<string>? Advisory = null, string? NotReviewed = null) Report
}

```

<div id="Review-class-diagram"></div>

##### `Review` class diagram

```mermaid
classDiagram
class Review{
}

```

<div id="PostClaudeReviewTests.FailingGh-class-diagram"></div>

##### `PostClaudeReviewTests.FailingGh` class diagram

```mermaid
classDiagram
class FailingGh{
    +string Path
    +string Gh
    +.ctor(string? script = null) FailingGh
    +Dispose() void
}

```

<div id="PostClaudeReviewTests.FakeGitHub-class-diagram"></div>

##### `PostClaudeReviewTests.FakeGitHub` class diagram

```mermaid
classDiagram
class FakeGitHub{
}

```

<div id="PostClaudeReviewTests-class-diagram"></div>

##### `PostClaudeReviewTests` class diagram

```mermaid
classDiagram
class PostClaudeReviewTests{
    -string Head$
    -string Patch$
    -Dictionary<string, int>? lengths
    -Dictionary<string, int>? 
    -string? fail
    -List<JsonElement> files
    -Dictionary<string, int> lengths
    -string Scripts$
    -string Jwt$
    -string[] Tokens$
    -string[] Prefixed$
    -string RedactInPython$
    -import json
    -import re
    -import sys
    -import textwrap
    -True workflow
    -True fn
    +Exception? ReadError
    +List<(BigInteger Number, JsonElement Review)> Posted
    +List<string> Updates
    +Func<JsonElement>? Answer
    +TheoryData<string, string> LinkErrors$
    +TheoryData<string, string, string> MalformedListings$
    +TheoryData<string> FalsyPatches$
    +TheoryData<string> JsonValues$
    +TheoryData<string, string?> UnhashableComments$
    +TheoryData<string> TokensAndPrefixed$
    +Json(string text)$ JsonElement
    +Json(JsonNode node)$ JsonElement
    +FindingsJson(params (string Path, int Line, string Body)[] findings)$ string
    +FindingsJsonWith(string summary, params (string Path, int Line, string Body)[] findings)$ string
    +Structured(JsonObject? report, params (string Path, int Line, string Body, string? Severity)[] findings)$ string
    +.ctor() PostClaudeReviewTests
    +LineCount(string path, string reference) int?
    +PullFiles(BigInteger number) List<JsonElement>
    +CreateReview(BigInteger number, Review review) JsonElement
    +ReviewComments(BigInteger number, string reviewId) List<JsonElement>
    +UpdateReview(BigInteger number, string reviewId, string body) void
    +Review(int index = 0) JsonElement
    +Body(int index = 0) string
    +Comments(int index = 0) List<JsonElement>
    +PullFiles_GhFailsWithStderr_KeepsItOutOfTheErrorAndTheLog() void
    +PullFiles_GhWritesMuchToStderr_StillFinishes() Task
    +Run_LinkingFailure_NamesTheErrorAsPythonDid(string thrown, string name) void
    +DiffLines_MalformedListing_FailsAsThePythonDid(string file, string name, string message) void
    +DiffLines_PatchOf4300Digits_IsATruthyInt() void
    +DiffLines_FalsyPatch_IsNoPatch(string patch) void
    +DiffLines_FilenameThatIsNotAString_TakesNoFinding() void
    +Iterate_DictOrString_IteratesItAsPythonDoes() void
    +Parse_HugeIntegerOrDeepNesting_TakesPythonsLimits() void
    +CreateAndUpdateReview_GhReadsNoInput_FailsWithItsExit() void
    +Str_AnyJsonValue_MatchesPythonsStr(string json) Task
    +ThreadLinks_CommentThatCannotBeAKey_FailsAsThePythonDid(string comment, string? message) void
    +ParseFindings_AnswerThatIsNotJson_NamesWhereAndQuotesNoneOfIt() void
    +Run_NegativeNumber_WritesPythonsMinusInAnyCulture() void
    +PostedStrings(FakeGitHub gh)$ List<string>
    +Run_Credential_RedactsItEverywhereAndWarns(string token) void
    +Run_CredentialInTheStructuredFields_RedactsIt() void
    +Run_ReviewJobsRedactions_CountsThem() void
    +Run_NamesShapedLooselyLikeTokens_DoesNotRedactThem(string text) void
    +Run_OrdinaryText_DoesNotRedactIt() void
    +.ctor(workflow , encoding  = null) PostClaudeReviewTests
    +.ctor() PostClaudeReviewTests
    +.ctor() PostClaudeReviewTests
    +.ctor(i , i , line , in enumerate , (lines, ) , strip , (, ) ) PostClaudeReviewTests
    +.ctor(i , i , in range , (step, len) , (lines, ) ) PostClaudeReviewTests
    +.ctor() PostClaudeReviewTests
    +.ctor(i , i , in range , (start, len) , (lines, ) ) PostClaudeReviewTests
    +.ctor() PostClaudeReviewTests
    +.ctor(lines[,] ) PostClaudeReviewTests
}

```

<div id="PostClaudeReviewTimingTests-class-diagram"></div>

##### `PostClaudeReviewTimingTests` class diagram

```mermaid
classDiagram
class PostClaudeReviewTimingTests{
    +TheoryData<string> LongSuggestionBodies$
    +TheoryData<string> LongRedactionInput$
    +VetAndDefuseSuggestions_LongInput_TakesLinearTime(string body) void
    +RedactCredentials_LongInput_TakesLinearTime(string text) void
    +Redact_PathPastTheLimit_GetsTheFullRule() void
}

```

<div id="Result-class-diagram"></div>

##### `Result` class diagram

```mermaid
classDiagram
IEquatable~Result~ <|-- Result : implements
class Result{
    +int Code
    +string Out
    +string Err
    +FakeGitHub Gh
    +.ctor(int Code, string Out, string Err, FakeGitHub Gh) Result
}

```

<div id="BackfillBlogPostsTests-class-diagram"></div>

##### `BackfillBlogPostsTests` class diagram

```mermaid
classDiagram
class BackfillBlogPostsTests{
    -string Repo$
    -string tmp
    -int Calls
    +TheoryData<string?, long[]?> PrNumbers$
    +Dispose() void
    +Release(string tag, long? pr, string published = "2026-09-20T10:00:00Z")$ JsonObject
    +Write(string path, string text)$ void
    +Read(string path)$ string
    +MakeRepo(string root)$ string
    +ReadAll(string root)$ SortedDictionary<string, string>
    +Posts(string root)$ List<string>
    +BlogDir(string root)$ string
    +Set(params long[] numbers)$ HashSet<BigInteger>
    +List(params long[] numbers)$ List<BigInteger>
    +Selected(params (long Pr, string Tag)[] pairs)$ List<(BigInteger, string)>
    +Select(string blogDir, bool regenerate = false, ISet<BigInteger>? only = null)$ List<(BigInteger, string)>
    +Run(string root, IReleaseGitHub gh, bool regenerate = false, string? apiKey = null, UrlOpen? urlopen = null, ISet<BigInteger>? waitFor = null, Action<int>? sleep = null, TextWriter? log = null)$ List<BigInteger>
    +ParsePrNumbers_Text_ReturnsTheNumbersOrNull(string? text, long[]? expected) void
    +ParsePrNumbers_NonNumericEntry_Throws() void
    +SelectReleases_ReleasesWithoutAPost_SelectsThemOldestFirst() void
    +SelectReleases_Regenerate_SelectsEveryReleaseWithASourcePr() void
    +SelectReleases_PrNumbersGiven_LimitsTheSelectionToThem() void
    +SelectReleases_PostForPr1_DoesNotCountForPr10() void
    +Run_MissingPosts_WritesThemWithTheExistingTags() void
    +Run_DependabotRelease_WritesItsPostWithoutASummary() void
    +Run_SecondRunWithoutRegenerate_ChangesNothing() void
    +Run_NoMissingPosts_StillCopiesAnEditedReadmeToDocs() void
    +Run_Regenerate_ReplacesOldFormatPosts() void
    +Run_RegenerateTwice_ChangesNothing() void
    +CallMain(string[] argv, Dictionary<string, string>? environment = null)$ Inputs
    +Command_Inputs_PassesThemToRun() void
    +Releases() List<JsonNode?>
}

```

<div id="CheckCentralPinsTests-class-diagram"></div>

##### `CheckCentralPinsTests` class diagram

```mermaid
classDiagram
class CheckCentralPinsTests{
    -string Transitive$
    -string Command$
    -string tmp
    -Caps Defaults$
    -string Hostile$
    +TheoryData<string> EmptySettings$
    +Dispose() void
    +Write(string path, string text)$ string
    +WriteBytes(string path, byte[] data)$ string
    +Central(string root, string items, string properties = null, string folder = "", string name = "Directory.Packages.props")$ string
    +Project(string root, string relative, string body, string sdk = "Microsoft.NET.Sdk")$ string
    +Setting(string value, params (string Name, string Text)[] others)$ string
    +Pins(Caps? caps = null, Files? files = null, string? actions = null)$ CentralPins
    +Check(string root, Caps? caps = null, Files? files = null)$ Findings
    +Unreferenced(string root)$ List<string>
    +Run(string root, Caps? caps = null, Files? files = null, string? actions = null)$ (int Code, string Out, string Err)
    +RunCi(string root, Caps? caps = null)$ string
    +Lines(string text)$ List<string>
    +Run_PinNoProjectReferences_ReportsIt() void
    +Run_EveryPinReferenced_Passes() void
    +Run_UnreferencedPinWithoutTransitivePinning_Passes() void
    +Run_NoCentralPackageManagement_Passes() void
    +Check_TransitivePinningSetting_IgnoresCaseAndSpaces(string value) void
    +Run_TransitivePinningOtherThanTrue_TreatsItAsOff(string value) void
    +Check_TransitivePinningInDirectoryBuildProps_CountsIt() void
    +Check_SettingFromAPropertySetToTrue_IsOn(string value) void
    +Check_SettingFromAPropertySetToAnythingElse_IsOff() void
    +Check_SettingFromAPropertyWithTrueAmongItsValues_IsOn() void
    +Check_UnreadableSetting_CountsAsOnAndIsNamed(string value) void
    +Run_UnreadableSettingWithEveryPinReferenced_Passes() void
    +Check_UnreadableSettingSetOften_IsNamedOnce() void
    +Check_LaterFalseAfterTrue_StaysOn(bool split) void
    +Check_TrueInTheSameFileAsAnUnreadableSetting_SettlesIt() void
    +Check_LiteralTrueElsewhere_SettlesItAndNamesNoSetting() void
    +RunCi_UnreadableSetting_CannotStartAWorkflowCommand() void
    +Check_LiteralSettingOfAnyLength_ComparesItAsWritten(int extra) void
    +Check_SettingEmptyOrResolvingToNothing_IsOffWithNoNotice(string properties) void
    +Check_SettingMixingProperties_ResolvesItWhole() void
    +Check_SelfReferencingSetting_CountsAsOn() void
    +Check_SettingPastMaxExpansions_CountsAsOn(int count, bool readable) void
    +Run_SettingPastTheRunsBudget_DoesNotPass() void
    +Check_PinListedTwice_ReportsItOnce() void
    +Check_IncludeWithSeveralIds_ReadsEachId() void
    +Check_PinUnderChooseOrAConditionedItemGroup_ChecksIt() void
    +Check_NestedCentralFileInAnyCase_ChecksIt() void
    +Check_PinWithAReasonCommentRightBeforeIt_KeepsIt(string comment) void
    +Check_ReasonComment_CoversOnlyThePinRightAfterIt() void
    +Check_ReasonCommentSeparatedByAnElement_IsNoReason() void
    +Check_TwoCommentsBeforeAPin_CountsOnlyTheLast() void
    +Check_GroupHeadingComment_IsNoReason() void
    +Check_ReasonCommentWithoutAReason_IsNoReason(string comment) void
    +Check_IdsInDifferentCase_MatchThem() void
    +Check_EachKindOfReference_CountsIt(string element) void
    +Check_ReferenceInAnyMsbuildFile_CountsIt(string suffix) void
    +Check_FileThatIsNotMsbuild_DoesNotReadIt(string name) void
    +Check_MsbuildSdk_CountsAsAReference() void
    +Check_ProjectWithTheLegacyNamespaceOrAPrefix_ReadsIt() void
    +Check_FileInAnyEncodingMsbuildReads_ReadsIt(string encoding, string prefix) void
    +Check_ReferenceBuiltFromAProperty_ResolvesIt() void
    +Check_PropertyWithSeveralValues_ResolvesToEach() void
    +Check_PinBuiltFromAProperty_ResolvesIt() void
    +Run_UnreadableReference_TurnsTheReportIntoWarnings(string reference) void
    +Check_UnreadablePin_LeavesItAlone() void
    +Caps_Defaults_AreTheDocumentedOnes() void
    +Expansions(int count) void
    +Check_ReferencePastMaxExpansionsCombinations_CannotBeRead(int count, bool readable) void
    +Check_SeveralProperties_MultiplyTheCombinations() void
    +Check_PropertyValueOverMaxValueCharacters_CannotBeRead(int extra, bool readable) void
    +Check_NameGrowingPastMaxValueCharacters_IsNotBuilt(int extra, bool readable) void
    +Check_LengthBound_TakesEachPropertysLongestValue() void
    +Check_IdOverMaxIdCharacters_CannotBeRead(int extra, bool readable) void
    +Check_PropertyValues_CountsThemBeforeSorting() void
    +Check_PropertySetAnywhereInAnyForm_ReadsIt(string group) void
    +Check_PropertyHoldingAList_ResolvesToEachId() void
    +Check_ValueSplitAcrossManyChunks_ReadsItWhole() void
    +Run_PinResolvingToSeveralIds_ReportsEachUnreferencedIdInOrder() void
    +Run_UnreadableReferences_ListsEachOnceInOrder() void
    +RunCi_UnreadableReference_CannotStartAWorkflowCommand() void
    +Run_SeveralProblems_ReportsThemInOrder() void
    +Run_ManyLinesOfAKind_PrintsAtMostMaxShown() void
    +Run_ExactlyMaxShownLines_PrintsAllWithoutAMoreLine() void
    +Run_RepoBiggerThanTheRunsBudget_Fails(string cap, string kind) void
    +Run_ListEntriesAndResolvedIds_CountAgainstTheIdsBudget(string include, int used) void
    +Ids_AbsentEmptyOrListValue_CountsEachEntryAgainstTheIdsBudget(string? value, int cost) void
    +GlobalJsonSdks_LongSdkName_LeavesItOutAndCountsEachAsAnId() void
    +Run_Combinations_CountAgainstTheRunsBudgetOncePerName() void
    +Run_FileNestedOverMaxDepth_SkipsIt(int depth, bool read) void
    +Run_FileNestedFarDeeper_SkipsItWithoutCrashing() void
    +Run_FileInAnEncodingDotnetCannotDecode_SkipsIt(string encoding) void
    +Run_GlobalJsonMsbuildSdksInAnyHostForm_CountsThem(string text) void
    +Check_NestedGlobalJson_CountsIt() void
    +Run_GlobalJsonWithoutMsbuildSdks_NamesNone(string text) void
    +Run_GlobalJsonTheHostCannotRead_SkipsItWithANotice(string data) void
    +Check_RestoreAndBuildOutputFolders_SkipsThem() void
    +Run_MalformedFileWithPinningOff_SkipsItWithANotice(string data) void
    +Run_MalformedFile_OnlyMakesTheCheckStricter() void
    +Run_DoctypeOrEntityDeclaration_RefusesIt() void
    +Run_SymlinkedOrDanglingFile_DoesNotFollowIt() void
    +MakeFifo(string path)$ void
    +Within<T>(Func<T> work)$ T
    +RunWithin(string root, Files? files = null, Caps? caps = null)$ (int Code, string Out, string Err)
    +Run_Fifo_DoesNotReadIt() void
    +Run_FileOverMaxBytes_DoesNotReadIt(int extra, bool read) void
    +Small(string path)$ Stand
    +Run_FileGrownPastMaxBytesSinceLstat_DoesNotReadIt() void
    +Run_GlobalJsonGrownPastItsCapSinceLstat_SkipsIt() void
    +Run_UnreadableFile_FailsAndSaysWhy() void
    +Regular(string path)$ Stand
    +Run_PathThatBecameAFifoAfterLstat_DoesNotReadIt() void
    +Run_PathThatBecameASymlinkAfterLstat_DoesNotFollowIt() void
    +Run_UnreadableCentralFile_Fails() void
    +Run_SymlinkedCentralFile_Fails() void
    +Run_MalformedFileNamingPinsOrTheSetting_Fails(string body, string encoding) void
    +Run_RootIsNotAFolder_Fails() void
    +Unlistable(string folder)$ Stand
    +Run_UnlistableFolder_Fails() void
    +Run_UnlistableRoot_Fails() void
    +Run_SymlinkedFolder_Fails() void
    +Run_UncheckableFileWithWarnings_StillFails() void
    +Run_UncheckableFile_EndsTheReportAfterThePins() void
    +Run_UncheckableFile_NeverReportsAPass(string properties, string items) void
    +Run_SkippedFileWithAnUnresolvablePin_Fails() void
    +Run_SkippedFileWithAPinBuiltFromAProperty_Fails() void
    +Run_SkippedFileWithAPinNoFileCanMakeReadable_StaysANotice(string pin) void
    +Run_SkippedFileWithoutPinningOrForAKeptPin_StaysANotice(string properties, string items) void
    +Run_SkippedFileWhenEveryPinResolves_StaysANotice() void
    +Run_ManyNoticesAndErrors_PrintsAtMostMaxShown(string kind, string setup) void
    +RunCi_LongPath_CutsItInTheFileProperty() void
    +Run_LongNameOrPath_CutsItWhereItIsPrinted() void
    +Run_DescriptorRefusedAfterFstat_ClosesIt() void
    +Run_DescriptorWhoseFstatFails_ClosesIt() void
    +Run_DescriptorRead_ClosesItOnce() void
    +Run_GithubActions_WritesAnErrorAnnotationNamingTheFile() void
    +Run_GithubActionsOtherThanTrue_WritesPlainLines(string value) void
    +RunCi_WarningsAndNotices_WritesThemAsAnnotations() void
    +RunCi_Id_CannotStartAWorkflowCommand() void
    +Run_IdWithTerminalControls_CannotMoveTheTerminal() void
    +Printable_TextOverMaxPrinted_CutsIt(int extra, bool cut) void
    +WithoutComments_CommentsAndTrailingCommas_StripsThemAsTheHostDoes(string text, string expected) void
    +Run_GlobalJsonAtItsCap_ReadsIt() void
    +Run_MoreThanMaxGlobalJsonFiles_ReadsOnlyTheFirst() void
    +Run_GlobalJsonOverItsCap_SkipsItWithoutOpeningIt() void
    +EscapeDataAndEscapeProperty_SpecialCharacters_EscapesThemAsTheRunnerDoes() void
    +RunCi_PathWithALineBreak_CannotStartALineInTheFileProperty() void
    +RunCi_PathWithSeparators_CannotBreakTheFileProperty() void
    +CiWorkflow_BuildJob_RunsTheCheckAfterSetupDotnetAndBeforeRestore() void
    +Check_ProblemsInSeveralFolders_ComeInOsWalkOrder() void
    +Run_FileVanishedSinceTheWalk_CannotBeRead() void
    +StrError_OsExceptions_GivesTheirStrerror() void
    +Open_SymlinkOrFifo_FollowsNoSymlinkAndWaitsOnNoFifo() void
    +Check_ReasonMarkerWithNonAsciiCaseFolds_ReadsItInAsciiAlone() void
    +PyLen_AstralAndLoneSurrogates_CountsCodePoints() void
}

```

<div id="CheckCentralPinsTimingTests-class-diagram"></div>

##### `CheckCentralPinsTimingTests` class diagram

```mermaid
classDiagram
class CheckCentralPinsTimingTests{
    -string tmp
    +Dispose() void
    +Check_LargeText_ReadsItInLinearTime() void
    +Check_GlobalJsonAtItsCap_ReadsItInBoundedTimeAndMemory(string piece, int count) void
}

```

<div id="CiScriptStepsTests-class-diagram"></div>

##### `CiScriptStepsTests` class diagram

```mermaid
classDiagram
class CiScriptStepsTests{
    +RunsScript()$ Regex
    +Jobs(string workflow = "ci.yml")$ List<(string Job, HashSet<string> Env, List<(string Run, HashSet<string> Env, bool SetupDotnet)> Steps)>
    +Workflow_EachScriptItRuns_IsBuiltFirstInAStepWithoutTestEnv(string workflow, int expected) void
    +Workflow_PortedScript_RunsTheCsNotThePy(string workflow, string script) void
    +CiWorkflow_TestEnvSecret_IsOnlyOnTheLoadStep() void
    +CiWorkflow_TestEnvSteps_RunOnlyWhenTheMatrixEntryUsesTestEnv(string name) void
}

```

<div id="CodeMetricsTests-class-diagram"></div>

##### `CodeMetricsTests` class diagram

```mermaid
classDiagram
class CodeMetricsTests{
    -string ActionPrefix$
    -string CheckoutPrefix$
    -string RemovalStep$
    -string RemovalLine$
    -string[] RunnerFiles$
    +Build_MeasuresOnlyTheSolutionsProjects() void
    +Measured_AProjectOutsideTheSolution_IsFound(string planted) void
    +Measured_WithOnlyTheCheckoutBeforeTheAction_FindsTheParityFixtures() void
    +Measured_ARemovalThroughGitHubWorkspace_RemovesTheFixtures() void
    +Measured_AnEditThatKeepsTheFixtures_FindsThem(string mutant) void
    +Measured_AnEditItCantModel_Fails(string mutant, string named) void
    +Bash_GivesAStepOnlyTheWalksEnvironment() void
    +FromParity(string path)$ bool
    +Mutated(string mutant)$ YamlMappingNode
    +Scalar(string value)$ YamlScalarNode
    +Map(params (string Key, YamlNode Value)[] pairs)$ YamlMappingNode
    +SolutionProjects()$ SortedSet<string>
    +TrackedProjects()$ List<string>
    +Measured(YamlMappingNode root, IEnumerable<string> projects)$ SortedSet<string>
    +Entries(string folder)$ HashSet<string>
    +Bash(string folder, string script, Dictionary<string, string> env, string name)$ string
    +Sudo()$ Regex
    +Literal(string value)$ string
    +QuotedExpression()$ Regex
    +Workflow()$ YamlMappingNode
    +Job(YamlMappingNode root)$ YamlMappingNode
    +BuildSteps(YamlMappingNode root)$ YamlSequenceNode
    +Child(YamlNode? node, string key)$ YamlNode?
    +Text(YamlNode? node, string key)$ string
}

```

<div id="DetectChangesTests-class-diagram"></div>

##### `DetectChangesTests` class diagram

```mermaid
classDiagram
class DetectChangesTests{
    -string ActionsBranch$
    +TheoryData<string[], string, string, bool> Bumps$
    +Git(string repo, params string[] args)$ void
    +Write(string repo, string path, string text)$ void
    +Classify(Repo repo)$ bool
    +RunMain(Repo repo, params string[] args)$ (int Code, string Stdout)
    +IsDoc_Path_ReturnsWhetherItIsDocumentation(string path, bool doc) void
    +IsCodeChange_DocsOnlyChange_ReturnsFalse() void
    +IsCodeChange_CodeChange_ReturnsTrue() void
    +IsCodeChange_MixedChange_ReturnsTrue() void
    +IsCodeChange_EmptyDiff_ReturnsTrue() void
    +IsCodeChange_CodeMovedIntoDocs_ReturnsTrue() void
    +IsCodeChange_CodeRenamedToAMdName_ReturnsTrue() void
    +IsCodeChange_CodeDeleted_ReturnsTrue() void
    +ChangedPaths_NamesWithSpacesAndNewlines_KeepsThemWhole() void
    +Run_DocsOnlyChange_WritesTheOutputAndANotice() void
    +Run_CodeChange_NamesTheFirstCodePath() void
    +Run_CodePathWithLineBreaks_CannotStartAWorkflowCommand() void
    +Run_UnknownBase_Fails() void
}

```

<div id="DiscoverTestsTests-class-diagram"></div>

##### `DiscoverTestsTests` class diagram

```mermaid
classDiagram
class DiscoverTestsTests{
    -string True$
    -string ImportParent$
    -string tmp
    -string UsesTestEnv$
    +Dispose() void
    +WriteFile(string path, string text)$ void
    +Project(string root, string folder, string body = "")$ string
    +Props(string directory, string body)$ void
    +PropsFile(string directory, string body, string outside = "")$ void
    +When(string condition, string body)$ string
    +Names(string root, TextWriter? log = null)$ List<string>
    +RunMain(params string[] args)$ (int Code, string Stdout, string Stderr)
    +Run(string root) (int Code, string Output, string Stdout)
    +IsTestProject_CsprojSetsIsTestProject_ReturnsTrue() void
    +IsTestProject_ProjectSettingNothing_ReturnsFalse() void
    +IsTestProject_SetInTestsDirectoryBuildProps_ReturnsTrue() void
    +IsTestProject_CsprojOverridesDirectoryBuildProps_UsesTheCsprojValue() void
    +IsTestProject_SeveralDirectoryBuildProps_ReadsOnlyTheNearest() void
    +IsTestProject_NearerPropsImportingItsParent_InheritsIt() void
    +IsTestProject_NearerPropsAndParentDisagree_UsesTheNearer() void
    +IsTestProject_RootDirectoryBuildProps_CountsIt() void
    +IsTestProject_ConditionalSetting_AppliesOnlyWhereTheConditionHolds() void
    +IsTestProject_EachConditionShape_EvaluatesIt(string condition, string expected) void
    +IsTestProject_ConditionOnThePropertyItself_EvaluatesIt() void
    +IsTestProject_ConditionThatDoesNotHold_KeepsTheEarlierValue() void
    +IsTestProject_UnknownCondition_CountsAsHoldingAndLogsIt() void
    +IsTestProject_ProjectWithTheMsbuildNamespace_ReadsIt() void
    +IsTestProject_PropertyNameInAnyCase_ReadsIt() void
    +IsTestProject_ValueWithOtherCaseAndWhitespace_MatchesIt() void
    +Matrix_TestProject_CarriesItsSettings() void
    +UsesTestEnvByName(string root)$ Dictionary<string, bool>
    +UsesTestEnv_ProjectSettingNothing_IsFalse() void
    +UsesTestEnv_CsprojOptsIn_IsTrueForItOnly() void
    +UsesTestEnv_SetInDirectoryBuildPropsAndOverriddenInACsproj_ResolvesAsIsTestProjectDoes() void
    +UsesTestEnv_ValueOtherThanTrueOrFalse_IsIgnored() void
    +UsesTestEnv_ConditionItCannotEvaluate_CountsAsNotHoldingAndWarns() void
    +UsesTestEnv_ConditionWithAnUnresolvedPropertyReference_CountsAsNotHoldingAndWarns(string condition) void
    +IsTestProject_ConditionWithAPropertyReference_IsStillReadLiterally() void
    +Repo_TestProjectsUsingTestEnv_AreTheOnesWhoseSubjectIsTheUi() void
    +Repo_WorkflowsTests_DoesNotUseTestEnv() void
    +Run_TestProjects_WritesTheMatrixAndHasTests() void
    +Run_NoProjects_SkipsTests() void
    +Run_ProjectsButNoTestProject_Fails() void
    +RunList_TestProjects_PrintsEachPath() void
    +RunList_Messages_KeepsThemOffStdout() void
    +RunList_NoProjects_PrintsNothing() void
    +RunList_ProjectsButNoTestProject_Fails() void
    +Run_OutputAndListTogetherOrNeither_FailsWithAUsageError() void
    +Matrix_SpecialCharacters_EscapesWhatJsonDumpsEscapes() void
    +Resolve_PathWithoutSymlinks_ReadsItAsPathlibDoes(string path, string resolved) void
    +Resolve_PathWithSymlinks_FollowsEachBeforeThePartsAfterIt() void
    +Resolve_SymlinkLoop_StopsAtIt() void
    +ConditionHolds_ConditionShapes_ReadsOnlyTheShapesItKnows(string condition, string name, bool? holds) void
}

```

<div id="DraftReleaseTests-class-diagram"></div>

##### `DraftReleaseTests` class diagram

```mermaid
classDiagram
class DraftReleaseTests{
    -string Notes$
    -string tmp
    +Dispose() void
    +SourcePrOf(string body)$ BigInteger?
    +RunMain(string[] args, string stdin)$ (int Code, string Out, string Err)
    +PublishBody_DraftWithoutAMarker_AppendsTheNotes() void
    +PublishBody_EmptyDraft_ReturnsJustTheNotes() void
    +PublishBody_DraftNamingThisPrOnItsOwnLine_ReturnsItUnchanged() void
    +PublishBody_CrlfDraftNamingThisPr_ReturnsItUnchanged() void
    +PublishBody_DraftNamingThisPrInsideALongerLine_AddsItsOwnLine() void
    +PublishBody_DraftNamingAnotherPr_Throws(string body) void
    +PublishBody_SimilarPrNumber_MatchesOnlyTheExactNumber() void
    +NamedPrs_Markers_MatchThePlanner(string body) void
    +Run_DraftAndNotes_PrintsTheBody() void
    +Run_DraftNamingAnotherPr_FailsWithTheErrorOnStderr() void
    +NamedPrs_MarkersWithAnyDecimalDigits_MatchThePlanner(string body) void
    +NamedPrs_SeveralMarkers_NamesEachInOrder() void
    +PublishBody_ThisPrsNumberOnItsOwnLine_IsItsMarker(string body, int pr) void
    +PublishBody_NegativePr_IsAnotherPrThanItsNumber() void
    +Run_NotesFile_ReadsItAsUtf8TranslatingLineEndingsAndKeepingTheBom() void
    +Run_NotesThatAreNotUtf8_Fails() void
    +Run_MissingNotesFile_FailsBeforeReadingStdin() void
    +Run_DraftWithoutATag_NamesIt() void
    +Run_PrThatIsNotAnInt_FailsWithAUsageError(string pr, string error) void
    +Run_Help_PrintsTheUsage() void
}

```

<div id="EnvironmentSecretsTests-class-diagram"></div>

##### `EnvironmentSecretsTests` class diagram

```mermaid
classDiagram
class EnvironmentSecretsTests{
    -Dictionary<string, HashSet<string>> Environments$
    -(string Workflow, string Job, string Secret)[] Exceptions$
    -push jobs
    +TheoryData<string, string, string> Excepted$
    +IEnumerable<string> Workflows$
    +IsException(string workflow, string job, string secret)$ bool
    +Exception_IsReadByItsJob_AndHeldByNoEnvironment(string workflow, string job, string secret) void
    +SecretsDoc_TableAndExceptions_MatchTheTests() void
    +DocFailures_ExceptionParagraphMissingAnException_Fails(string stated, string replacement) void
    +DocFailures(string doc)$ List<string>
    +ExceptionParagraph(string doc)$ string
    +Code()$ Regex
    +SecretReference()$ Regex
    +Expression()$ Regex
    +OtherSecretsRead()$ Regex
    +WorkflowsIn(string folder)$ IEnumerable<string>
    +Root(string workflow)$ YamlMappingNode
    +Parse(string text)$ YamlMappingNode
    +Child(YamlNode? node, string key)$ YamlNode?
    +Scalars(YamlNode? node)$ IEnumerable<string>
    +Jobs(string workflow)$ IEnumerable<(string Id, YamlMappingNode Body)>
    +Jobs(YamlMappingNode root)$ IEnumerable<(string Id, YamlMappingNode Body)>
    +Secrets(YamlNode? node)$ SortedSet<string>
    +EnvironmentOf(YamlMappingNode job)$ string?
    +EverySecretAJobNames_IsHeldByTheJobsEnvironment() void
    +HeldFailures(string workflow, YamlMappingNode root)$ IEnumerable<string>
    +EveryEnvironment_IsNamedStatically_AndIsOneOriginHas() void
    +EverySecret_IsReadAsSecretsDotName() void
    +ReadFailures(string workflow, YamlMappingNode root)$ IEnumerable<string>
    +Planted(string environment, string expression)$ string
}

```

<div id="BackfillBlogPostsTests.FakeGitHub-class-diagram"></div>

##### `BackfillBlogPostsTests.FakeGitHub` class diagram

```mermaid
classDiagram
IReleaseGitHub <|-- FakeGitHub : implements
class FakeGitHub{
    -Dictionary<long, JsonObject> Pulls
    -List<JsonObject> ReleasesData
    -List<long> Pulled
    +.ctor() FakeGitHub
    +Pull(long number) JsonNode?
    +PullTitle(BigInteger number) string
    +Commits(long number) List<JsonNode?>
    +Files(long number) List<JsonNode?>
    +Releases() List<JsonNode?>
}

```

<div id="FakeGitHub-class-diagram"></div>

##### `FakeGitHub` class diagram

```mermaid
classDiagram
class FakeGitHub{
}

```

<div id="ReleasePostTests.FakeGitHub-class-diagram"></div>

##### `ReleasePostTests.FakeGitHub` class diagram

```mermaid
classDiagram
IReleaseGitHub <|-- FakeGitHub : implements
class FakeGitHub{
    -Dictionary<long, JsonObject> Pulls
    -List<JsonNode?> ReleasesData
    +.ctor(List<JsonNode?>? releases = null) FakeGitHub
}

```

<div id="GhTests-class-diagram"></div>

##### `GhTests` class diagram

```mermaid
classDiagram
class GhTests{
    -string ArgparseDetectChanges$
    -import argparse
    -import json
    -import sys
    -except SystemExit
    -string ArgparseDiscoverTests$
    -import argparse
    -import json
    -import sys
    -except SystemExit
    -string ArgparseDraftRelease$
    -import argparse
    -import json
    -import sys
    -except SystemExit
    +TheoryData<string[]> DetectChangesArguments$
    +TheoryData<string[]> DiscoverTestsArguments$
    +TheoryData<string[]> DraftReleaseArguments$
    +TheoryData<string> IntTexts$
    +TheoryData<string> ReprTexts$
    +TheoryData<string> PyTexts$
    +TheoryData<string> Bytes$
    +s.print(dumps , ([,,,,,], separators)  = null) (code,
    +Python(string program, params string[] args)$ (int Code, string Stdout, string Stderr)
    +Parser()$ Arguments
    +Argparse(string[] args)$ (int Code, string Parsed)
    +Parse(string[] args)$ (int Code, string Parsed)
    +Parse_DetectChangesOptions_MatchesArgparse(string[] args) void
    +Parse_UsageError_NamesTheProgramAndExitsTwo() void
    +s.print(dumps , ([,,], separators)  = null) (code,
    +ArgparseDiscover(string[] args)$ (int Code, string Parsed)
    +ParseDiscover(string[] args)$ (int Code, string Parsed)
    +Parse_RequiredMutuallyExclusiveGroup_MatchesArgparse(string[] args) void
    +s.print(dumps , ([,,], separators)  = null) (code,
    +ArgparseDraft(string[] args)$ (int Code, string Parsed)
    +ParseDraft(string[] args)$ (int Code, string Parsed)
    +Parse_IntOption_MatchesArgparse(string[] args) void
    +PyInt_Text_ReadsItAsPythonDoes(string text) void
    +PyRepr_Text_QuotesItAsPythonDoes(string text) void
    +PyStripAndSplitLines_Text_MatchesPython(string text) void
    +SurrogateEscapeDecode_Bytes_MatchesPythonsSurrogateescape(string hex) void
    +ScriptWrite_EscapedByte_SendsItAsItself() void
    +ScriptWhich_RelativePathFolder_SkipsIt(string folder) void
    +ScriptRun_Exception_ExitsOneWithAMessage() void
}

```

<div id="BackfillBlogPostsTests.LaggingGitHub-class-diagram"></div>

##### `BackfillBlogPostsTests.LaggingGitHub` class diagram

```mermaid
classDiagram
class LaggingGitHub{
}

```

<div id="LoadTestEnvTests-class-diagram"></div>

##### `LoadTestEnvTests` class diagram

```mermaid
classDiagram
class LoadTestEnvTests{
    -string tmp
    +Dispose() void
    +Run(string? testEnv = null) (int Code, string Output, string Log)
    +Parse_NameValueLines_ReadsThemAndSkipsBlanksAndComments() void
    +Parse_CrlfText_ReadsIt() void
    +Parse_LineThatIsNotNameValue_Throws(string line) void
    +Parse_ReservedName_Throws(string name) void
    +Parse_LowercaseNameThatOnlyLooksReserved_AcceptsIt() void
    +Parse_NodeOptions_Throws(string name) void
    +Run_Secret_MasksEachValueBeforeExportingIt() void
    +EscapeData_SpecialCharacters_EncodesWhatTheRunnerDecodes() void
    +Run_ValueWithSpecialCharacters_EscapesItBeforeMaskingIt() void
    +Run_EmptyValue_DoesNotMaskIt() void
    +Run_NoSecret_ExportsNothing(string? testEnv) void
    +Run_MalformedSecret_FailsWithoutPrintingValues() void
    +Run_NoEnvironmentGiven_ReadsTestEnvFromTheProcess() void
    +Run_NoOutput_FailsBeforeReadingTheSecret() void
}

```

<div id="ReleasePostTests.NodeCommand-class-diagram"></div>

##### `ReleasePostTests.NodeCommand` class diagram

```mermaid
classDiagram
IEquatable~NodeCommand~ <|-- NodeCommand : implements
class NodeCommand{
    +string FileName
    +string? Script
    +.ctor(string FileName, string? Script) NodeCommand
    +Start(params string[] arguments) ProcessStartInfo
}

```

<div id="ReleaseQueueTests.PagedGitHub-class-diagram"></div>

##### `ReleaseQueueTests.PagedGitHub` class diagram

```mermaid
classDiagram
class PagedGitHub{
}

```

<div id="PushCredentialTests-class-diagram"></div>

##### `PushCredentialTests` class diagram

```mermaid
classDiagram
class PushCredentialTests{
    -string Pat$
    +TheoryData<string, string, string> Jobs$
    +Root(string workflow)$ YamlMappingNode
    +Child(YamlNode node, string key)$ YamlNode?
    +Text(YamlNode node, string key)$ string
    +Scalars(YamlNode? node)$ IEnumerable<string>
    +Job(string workflow, string job)$ YamlMappingNode
    +Steps(string workflow, string job)$ List<YamlMappingNode>
    +Checkout_PersistsNoCredential_AndTakesNoPat(string workflow, string job, string push) void
    +OnlyThePushStep_NamesThePat(string workflow, string job, string push) void
    +StepsBeforeThePush_SeeNoPat(string workflow, string job, string push) void
    +GitToOrigin()$ Regex
    +GivesTheHeader(string line)$ bool
    +PushStep_GivesTheTokenToEachGitCallToOrigin_NeverToGitConfig(string workflow, string job, string push) void
    +Workflow_IgnoresArtipackedOnlyForAReadOnlyCredential(string workflow, string job, string push) void
}

```

<div id="ReleasePostTests-class-diagram"></div>

##### `ReleasePostTests` class diagram

```mermaid
classDiagram
class ReleasePostTests{
    -string UsageLine$
    -string Repo$
    -string tmp
    -string Outside$
    -string OtherOutside$
    -string Personal$
    -string RepoUrl$
    -string Adr$
    -string BrokenLinksBody$
    -string LintBreakingBody$
    -TheoryData<string, string> ParagraphBoundaries$
    -Func<int, string>[] CodeFindingShapes$
    -TheoryData<int> CodeFindingShapeIndexes$
    -string S$
    -Regex FenceMarker$
    -Regex Containers$
    -Regex AtxHeading$
    -Func<int, string>[] Shapes$
    -TheoryData<int> SectionShapeIndexes$
    -TheoryData<string> Hostile$
    -TheoryData<string, string> UnsafeLinks$
    -TheoryData<string, string> Unescapes$
    +Command(string[] argv, Dictionary<string, string>? environment = null) (int Code, string Out, string Err, string? Repository)
    +Command_RepositorySources_PrefersRepoThenRepositoryThenGithubRepository(string[] argv, string variables, string expected) void
    +Command_UsageError_ExitsTwoBeforeAnyGhCall(string[] argv, string message) void
    +Command_TagAndPr_StripsTheTagAndReadsThePrAsIntDoes() void
    +Command_ApiKeyUnsetOrBlank_WritesNoSummary(string? key) void
    +Dispose() void
    +J(string json)$ JsonNode?
    +Many(string json)$ List<JsonNode?>
    +Pull(long number) JsonNode?
    +PullTitle(BigInteger number) string
    +Commits(long number) List<JsonNode?>
    +CopyEmailPin(string root)$ void
    +PinEmailPattern()$ string
    +SummaryOf(string text)$ UrlOpen
    +SummarySection(string post)$ string
    +EmailPattern_TheRepoPinSource_IsPinEmailsPattern() void
    +EmailPattern_NoSingleDefinition_Throws(string source) void
    +RedactEmails_AnAddressOutsideTheAllowlist_ReplacesTheWholeAddress() void
    +Run_SummaryHoldsAnAddressOutsideTheAllowlist_ReplacesItAndLogsOnlyTheCount() void
    +Run_SummaryHoldsAnAddressFollowedByANonAsciiLetter_RedactsIt(string letters) void
    +Run_SummaryHoldsOnlyAllowedAddresses_KeepsThemAndLogsNothing() void
    +Run_DescriptionHoldsAnAddress_LeavesItForThePrDescriptionCheck() void
    +Run_SummaryHoldsAnAddressAsAnEntity_LeavesNoAddressInThePost() void
    +Run_SummaryHoldsAnAddressOnlyItsPlainTextReads_LeavesNoAddressInThePostOrTheIndex(string template, string dot) void
    +Run_SummaryHoldsAnAddressOnlyItsExcerptParagraphReads_LeavesNoAddressInTheIndex() void
    +Run_SummaryHoldsAnAllowedAddressItsShortenedExcerptCuts_LeavesNoAddressInTheIndex(string local, string domain, string kept) void
    +Run_SummaryWhoseTabTidyLinesTurnsIntoEmphasis_LeavesNoAddressInTheIndex(string summary) void
    +RedactSummary_KeptSummary_LeavesNoAddressInTheRenderedPostOrItsCard() void
    +GitGrepFinds(string pattern, string file, string locale)$ bool
    +HasCUtf8()$ bool
    +Run_SummaryHoldsACaseFoldingLetter_LeavesNoAddressPinEmailFindsInAnyLocale(string template) void
    +RedactSummary_SummaryThatReadsAsAnAddressWithTheLongSAsAnS_DropsIt() void
    +SummaryAsWritten_AnyPrText_WritesTheSummaryAsRenderPostDoes() void
    +Run_SummaryWithARepoRelativeLink_IsRelinkedAndPassesTheChecks() Task
    +Run_SummaryWhoseRelinkedLinkHoldsAnAddress_IsDropped() void
    +Run_SummaryHoldsMarkupButNoAddress_KeepsItInThePostAndTheIndex() void
    +Run_NoPinSource_WritesThePostWithoutTheSummary() void
    +LinkRepo() string
    +RepoLinks_RepoRelativeLink_ResolvesFromTheBlogFolder(string text, string expected) void
    +RepoLinks_NameAtTheRootAndInTheBlogFolder_IsTheRootFile(string text, string expected, string expectedWithNoRepoUrl) void
    +RepoLinks_NoRepoUrl_LinksTheFileFromTheRepoRoot() void
    +RepoLinks_LinkInACodeSpanOverLines_IsLeftAsWritten(string text) void
    +RepoLinks_LinkOutsideACodeSpan_IsRelinked(string text, string expected) void
    +RepoLinks_LinkInIndentedCode_IsLeftAsWritten(string text) void
    +RepoLinks_IndentedProse_IsRelinked(string text, string expected) void
    +RenderPost_LinkInIndentedCode_IsLeftAsWritten() void
    +RepoLinks_LinkToAMissingAdr_LinksTheFileOnGitHub() void
    +RepoLinks_AdrPathOutsideALink_IsLeftAsWritten(string text) void
    +WritePost_RepoRelativeLinks_PassesTheBlogPostCheck() void
    +WritePost_RepoRelativeLinks_PassesCheckBlogPostsSh() Task
    +WriteAndCheckPost(string body, string? title = null) Task<(string Post, int Exit, string Output)>
    +WritePost_LinkKind_ResolvesAndPassesCheckBlogPostsSh(string body, string expected) Task
    +WritePost_LinkInTheTitle_PassesCheckBlogPostsSh(string title) Task
    +WritePost_CodeInAQuoteOrAList_PassesCheckBlogPostsSh(string body) Task
    +WritePost_DestinationWithABackslashEscape_IsLeftForTheCheckToFail() Task
    +RepoLinks_DestinationItCantReadAsAPath_IsLeftAsWritten(string text) void
    +RepoLinks_DestinationWithANul_IsLeftAsWritten(string text) void
    +RepoLinks_BlogFileNamedLikeAScheme_IsLinkedAsARelativePath(string text, string expected) void
    +RepoLinks_DefinitionWithItsDestinationOnTheNextLine_IsRelinked(string text, string expected) void
    +MissingAdrRecords(string text, string root)$ List<string>
    +UnresolvedAdrLinks(string text, string root)$ List<string>
    +TidyLines_TrailingWhitespace_KeepsOnlyAHardBreak(string text, string expected) void
    +TidyLines_HardTabs_BecomeSpacesOrAnEntity(string text, string expected) void
    +TidyLines_LineStartHash_IsEscapedUnlessAHeading(string text, string expected) void
    +TidyLines_CodeSpan_IsLeftAsItRenders(string text, string expected) void
    +TidyLines_MultiLineCodeSpan_IsLeftAsWritten(string text) void
    +TidyLines_MultiLineCodeSpan_LeavesOnlyItsOwnLinesAsWritten() void
    +RenderPost_MultiLineCodeSpanWithATab_IsLeftAsWritten() void
    +RenderPost_MultiLineRiskyCodeSpan_IsWrittenAsMainWritesIt(string body, string expected) void
    +TidyLines_FencedCode_IsLeftAsWritten() void
    +NestHeadings_HeadingSpacing_IsOneSpaceAndNoClosingHashes(string text, string expected) void
    +RenderPost_CodeSpanWithATab_WritesItAsCodeHtml() void
    +UpdateBlogIndex_Index_StartsWithAnH1() void
    +RenderPost_LintBreakingPrText_PassesMarkdownlint() Task
    +Lint_PostWithATrailingSpace_FailsMarkdownlint() Task
    +RequireLinter()$ NodeCommand
    +Lint(NodeCommand linter, string post) Task<(int Exit, string Output)>
    +NodeCommand_Start_PassesTheScriptThenTheArguments(string fileName, string? script, string[] expected) void
    +Touch(params string[] parts) string
    +Package(string modules, string bin = "", markdownlint , cli2 , markdownlint , cli2 , mjs ) string
    +PathOf(params string[] dirs)$ string
    +FindLinter_RepoPackageWithACmdShim_RunsNodeOnItsBinScript() void
    +FindLinter_BinAsAString_RunsNodeOnThatScript() void
    +FindLinter_WindowsGlobalInstall_RunsNodeExeOnTheScriptBesideTheCmdShim() void
    +FindLinter_PathExtInAnotherCaseThanTheFile_RunsTheNodeOnDisk(string file, string pathExt) void
    +FindLinter_TwoNodesThatDifferOnlyInCase_RunsTheFirstInOrdinalOrder() void
    +FindLinter_NodeCmdBesideNodeExe_RunsTheFirstInPathExtsOrder(string pathExt, string runs) void
    +FindLinter_MissingPathFolderUnderPathExt_IsSkipped() void
    +FindLinter_UnreadablePathFolderUnderPathExt_IsSkipped() void
    +FindLinter_UnixGlobalInstall_RunsNodeOnTheScriptInLibNodeModules() void
    +FindLinter_RepoPackageAndAGlobalOne_PrefersTheRepos() void
    +FindLinter_OnlyAnExecutableOnPath_RunsIt() void
    +FindLinter_ExecutableInAnEarlierPathFolderAndALaterPackage_RunsTheExecutable() void
    +FindLinter_OnlyACmdShimOnWindows_IsNotFound(string? pathExt) void
    +FindLinter_PackageButNoNode_IsNotFound() void
    +FindLinter_BinThatNamesNoScriptOfIt_IsNotFound(string bin) void
    +FindLinter(string name, string root, string? path, string? pathExt)$ NodeCommand?
    +NodeIn(string dir, string? pathExt)$ string?
    +Executables(string pathExt)$ IEnumerable<string>
    +BinScript(string package, string name)$ string?
    +HtmlEntities_Table_HoldsEveryNameHtmlUnescapeReads() void
    +SafeUnescape_CharacterReferences_ReadsThemAsHtmlUnescapeDoes(string text, string expected) void
    +Slugify_TitleWithNonAsciiLetters_LowersItAsPythonDoes(string title, string expected) void
    +LengthsAndCuts_AstralCharacters_CountCodePoints() void
    +DisplayDate_EveryFromisoformatForm_ReadsIt(string text, string expected) void
    +CaseInsensitiveMatching_NonAsciiLetters_MatchesWhatPythonMatches() void
    +UpdateTables_Files_ReadsThemAsPathReadTextDoes() void
    +SanitizeMarkdown_MalformedLabelOfAstralCharacters_ReadsItWithoutBacktracking(string opener) Task
    +Run_PrWithNoMergedAt_DatesItTodayInUtcEverywhere(string shape) void
    +SourcePrOf_Marker_ReadsItAsPythonsDigitClassAndIntDo(string body, string? expected) void
    +VersionKey_Version_ReadsItAsPythonsDigitClassAndIntDo(string tag, int major, int minor, int patch) void
    +SanitizerFormat(string shape, string a, string b)$ string
    +OutsideCodeLines(string post)$ List<string>
    +SanitizerCommit(string message)$ JsonObject
    +SanitizeMarkdown_CodeSpanAcrossLineBreaks_KeepsItACodeSpan(string body, string expected) void
    +SanitizeMarkdown_CodeSpanAtAParagraphEnd_EndsIt(string id, string shape) void
    +RebaseReadmeLinks_CodeSpanAtAParagraphEnd_EndsIt(string id, string shape) void
    +SanitizeAndRebase_CodeSpanOverAContinuationLine_StillCrossesIt(string id, string shape) void
    +UpdateBlogIndex_TitleWithABracket_CannotCloseItsLinkEarly() void
    +SanitizeMarkdown_LabelWithAnEscapedFootnoteOpener_NeutralizesIt() void
    +SanitizeMarkdown_CodeSpanHoldingAComment_FindsTheSpanFirst(string body, string expected) void
    +SanitizeInline_TitleWithCodeSpans_KeepsTheirCommentsAndLinks() void
    +RenderPost_CodeSpansAroundCommentsAndLinks_RendersThemInert(string body) void
    +SanitizeMarkdown_LinkBesideCode_StillNeutralizesIt(string body, string expected) void
    +SanitizeMarkdown_CodeWithTabs_KeepsThem(string body, string expected) void
    +SanitizeMarkdown_CodeWithBlankLines_KeepsThem(string body, string expected) void
    +UpdateReadme_CodeWithBlankLines_KeepsThem() void
    +SanitizeMarkdown_LinkTitleWithCode_KeepsIt() void
    +RebaseReadmeLinks_LinkTitleWithCode_KeepsIt(string text, string expected) void
    +UpdateBlogIndex_TitleWhoseBackticksPairDifferently_CannotCloseItsLink() void
    +SanitizeMarkdown_CloseBracketWithoutALabel_StartsNoLink(string body, string expected) void
    +SanitizeMarkdown_QuotedIndentedCode_KeepsItsBlankLines(string body, string expected) void
    +SanitizeMarkdown_IndentedCodeInDifferentContainers_KeepsThemApart(string body) void
    +SanitizeMarkdown_BacktickLineWithBackticksAfterIt_IsACodeSpan(string body, string expected) void
    +SanitizeAndRebase_AngleBracketDestination_KeepsItWorking(string body, string expected) void
    +SanitizeMarkdown_CodeSpanInAContainer_DropsTheMarkersOfItsLaterLines(string body, string expected) void
    +RebaseReadmeLinks_DefinitionWithBackticksInLabelAndTitle_RebasesIt() void
    +RebaseReadmeLinks_ReferenceDefinitions_ReadsThemBeforeCodeSpans(string text, string expected) void
    +SanitizeMarkdown_ReferenceDefinitionWithCode_KeepsIt() void
    +RebaseReadmeLinks_CloseBracketWithoutALabel_DoesNotRebaseIt(string text, string expected) void
    +RebaseReadmeLinks_InlineHtmlInALabel_ReadsItWhole(string text, string expected) void
    +SanitizeMarkdown_InlineHtmlInALabel_StillEscapesIt() void
    +SanitizeMarkdown_CommentAfterACloseBracketWithoutALabel_DropsIt() void
    +RebaseReadmeLinks_LinkHoldingALineEnding_RebasesIt(string text, string expected) void
    +SanitizeMarkdown_LinkHoldingALineEnding_NeutralizesIt(string body, string expected) void
    +RebaseReadmeLinks_DefinitionInsideACodeSpan_LeavesItAlone() void
    +FirstParagraph_HtmlLookingLines_SkipsOnlyRealHtmlBlocks(string summary, string expected) void
    +SanitizeInline_TitleLookingLikeAReferenceDefinition_KeepsItsCode() void
    +RenderCommits_SubjectLookingLikeAReferenceDefinition_NeverStartsOne(string subject, string expected) void
    +SanitizeAndRebase_AutolinkInALabel_DoesNotCloseIt(string text, string expected) void
    +RebaseReadmeLinks_ReferenceDefinition_KeepsItsLabelAndTitleAsWritten(string text, string expected) void
    +SanitizeMarkdown_EscapedAutolink_ScansItAsText(string body, string expected) void
    +ListFiles_RecordWithUnicodeLineSeparators_ReadsItWhole() void
    +CommitSubject_LineEndingsAndSeparators_EndsAtMarkdownsLineEndings(string message, string expected) void
    +RenderCommits_SubjectWithAUnicodeSeparator_RendersOneListItem(string separator) void
    +RenderCommits_SubjectWithALoneCr_RendersOnlyThePartBeforeIt() void
    +UpdateBlogIndex_TitleWithAUnicodeSeparator_KeepsItsRow(string separator) void
    +Slugify_Title_MatchesTheWorkflowSlug() void
    +RenderPost_Title_IsAValidYamlDoubleQuotedScalar() void
    +HeadingLevels(string post)$ List<int>
    +HeadingLevels_Text_CountsEveryHeadingLookingLine(string body, int[] expected) void
    +AssertOneH1AndNoSkippedLevels(string post)$ void
    +RenderPost_AnyPr_StartsWithOneH1AndNeverSkipsALevel() void
    +RenderPost_HeadingsInTheDescriptionAndSummary_KeepsThemNested(string description) void
    +NestHeadings_Headings_KeepsRelativeLevelsAndFencedCode() void
    +NestHeadings_SetextHeadings_ConvertsThemButKeepsThematicBreaks() void
    +NestHeadings_ClosingFenceThenAThematicBreak_KeepsTheFence() void
    +NestHeadings_AdjacentThematicBreaks_AreNotSetextText() void
    +NestHeadings_SetextHeading_TakesItsWholeParagraph() void
    +NestHeadings_SetextHeadings_FollowCommonmarkParagraphs(string text, string expected) void
    +NestHeadings_ContainersAndComments_ReachesIntoContainersAndSkipsComments(string text, string expected) void
    +RenderPost_FenceInAnHtmlComment_DoesNotSwallowTheRest(string comment) void
    +NestHeadings_DeeplyNestedContainers_DoesNotExhaustTheStack() void
    +NestHeadings_RawHtmlBlocks_LeavesThemAlone(string text, string expected) void
    +PostExcerpt_HtmlBlock_NeverUsesItAsTheExcerpt() void
    +NestHeadings_LineEndingsAndBlankLines_ReadsThemAsCommonmarkDoes(string text, string expected) void
    +CodeLines_TrailingCr_TreatsItAsPartOfTheLineEnding() void
    +NestHeadings_FenceLineWithAnInfoString_DoesNotCloseTheFence() void
    +Section_SummaryHeadingInsideThePrDescription_IgnoresIt() void
    +PostExcerpt_SummaryHeadingInsideAFencedExample_SkipsIt(string title, string level) void
    +Section_NestedDescriptionHeadings_DoNotEndIt() void
    +Section_PostsFromBeforeAndAfterTheH1Title_ReadsBoth(string title, string level) void
    +RenderCommits_Commits_ListsSubjectsOnly() void
    +RenderCommits_NoCommits_SaysSo() void
    +RenderFiles_Files_GroupsThemByAreaInFixedOrder() void
    +IsExcludedFromDiff_Path_ReturnsWhetherTheDiffLeavesItOut(string path, bool excluded) void
    +BuildDiff_ExcludedFiles_SkipsThem() void
    +BuildDiff_DiffPastTheLimit_TruncatesItWithANote() void
    +ReplaceBetween_Markers_KeepsThemAndTheirIndent() void
    +ReplaceBetween_NoMarkers_ReturnsNull() void
    +Run_MissingDocsReadme_LeavesItMissing() void
    +Run_ReadmeAndIndex_WritesTheirTables() void
    +RebaseReadmeLinks_RelativeLinks_RebasesThem(string text, string expected) void
    +RebaseReadmeLinks_AbsoluteAnchorQueryAndRootRelativeLinks_KeepsThem() void
    +RebaseReadmeLinks_FencedCode_LeavesItAlone() void
    +RebaseReadmeLinks_FencedCodeInBlockQuotes_LeavesItAlone() void
    +RebaseReadmeLinks_CodeSpansAndIndentedCode_LeavesThemAlone(string text) void
    +RebaseReadmeLinks_TextBesideCode_StillRebasesIt(string text, string expected) void
    +Run_ReadmeLinks_RebasesThemInDocsReadmeOnly() void
    +RenderBlogsHtml_ManyPosts_ShowsTheNewestTenFirst() void
    +NewestFirst_SameDayPosts_OrdersThemByReleaseVersion() void
    +Run_ReadmeWithoutMarkers_AddsTheReleasesSectionAfterAbout() void
    +Run_ReadmeWithALegacyDevBlogBlock_RemovesIt() void
    +Run_IndexHtmlWithoutMarkers_LeavesItAlone() void
    +Run_Twice_LeavesEveryFileUnchanged() void
    +Run_BlogIndex_ListsThePostOnce() void
    +UpdateBlogIndex_TitleMentioningADate_KeepsThePost() void
    +Tables_Separators_UseTheCompactStyle() void
    +UpdateBlogIndex_OldStyleSeparator_ReplacesIt() void
    +CardPost(string summary = "Release notes seed for v0.0.3 from PR #42.", string body = "")$ string
    +PostExcerpt_AiSummarySection_PrefersIt() void
    +PostExcerpt_FrontMatterSummary_PrefersItOverTheDescription() void
    +PostExcerpt_SeedSummaryHeadingsAndIssueReferences_SkipsThem() void
    +PostExcerpt_List_JoinsItAndKeepsSnakeCase() void
    +PostExcerpt_CodeBlocksAndTables_SkipsThem() void
    +PostExcerpt_NoDescription_ReturnsEmpty() void
    +Shorten_LongExcerpt_CutsItAtAWordWithAnEllipsis() void
    +DisplayDate_IsoAndOtherDates_FormatsOnlyIsoDates() void
    +RenderBlogsHtml_TitlesAndExcerpts_EscapesThem() void
    +RenderBlogsHtml_NoPosts_ShowsAnEmptyMessage() void
    +UpdateTables_RealPagesSiteTwice_LeavesItUnchanged() void
    +PostText(string root)$ string
    +Run_NoApiKey_WritesThePostWithoutASummary() void
    +FakeResponse(string data)$ byte[]
    +Run_ApiAnswers_IncludesTheSummary() void
    +ApiError(string error)$ Exception
    +Run_ApiFails_WritesThePostWithoutASummary(string error) void
    +Run_EmptyApiAnswer_WritesThePostWithoutASummary() void
    +Run_DependabotPrWithAKey_WritesNoSummary() void
    +Run_PostRewrittenUnderANewName_DropsTheOldOne() void
    +PostsForPr_PostNames_MatchesThePrTheNameStartsWith() void
    +UpdateTables_NoNewRelease_ListsTheExistingReleases() void
    +OutsideCode(string post)$ List<string>
    +RenderPost_RawHtml_KeepsItOutOfThePostOutsideCode(string body) void
    +RenderPostAndTables_PrTitle_EscapesItEverywhere() void
    +Tables_LiquidInATitleAutolink_EncodesIt(string title, string encoded) void
    +RenderPost_PrBody_EscapesIt() void
    +RenderPost_AiSummary_EscapesIt() void
    +RenderCommits_Subjects_EscapesThem() void
    +RenderFiles_FileNames_RendersThemAsCodeThatCannotBreakOut(string name, string expected) void
    +SanitizeMarkdown_Code_KeepsItsText() void
    +SanitizeMarkdown_CodeBlock_RewritesItAsAFenceBothParsersAgreeOn() void
    +SanitizeMarkdown_CodeBlockInAList_MovesItOut() void
    +SanitizeMarkdown_FenceLineThatWasNotAFence_EscapesIt() void
    +SanitizeMarkdown_HtmlComments_DropsThem() void
    +SanitizeMarkdown_UnsafeLinkSchemes_NeutralizesThem(string text, string expected) void
    +NeutralizeLinks_ControlsInAScheme_DoNotHideIt(string text, string expected) void
    +NeutralizeLinks_LineBreakInADefinitionsScheme_EndsTheScheme(string text, string expected) void
    +SanitizeMarkdown_Autolinks_KeepsThemWorking() void
    +SanitizeMarkdown_KramdownAttributeListsAndExtensions_NeutralizesThem(string text, string expected) void
    +RenderPost_TextWithEndraw_CannotEndTheRawBlock() void
    +PostExcerpt_EscapedText_ReadsItAsTheTextItStandsFor() void
    +SafeUnescape_AnyText_NeverThrows(string text, string expected) void
    +SanitizeMarkdown_OversizedCharacterReference_SanitizesItWithoutThrowing() void
}

```

<div id="ReleasePostTimingCollection-class-diagram"></div>

##### `ReleasePostTimingCollection` class diagram

```mermaid
classDiagram
class ReleasePostTimingCollection{
}

```

<div id="ReleasePostTimingTests-class-diagram"></div>

##### `ReleasePostTimingTests` class diagram

```mermaid
classDiagram
class ReleasePostTimingTests{
    -TheoryData<int> LinkShapeIndexes$
    -Func<int, string>[] LinkShapes$
    +AssertLinear(Func<int, string> shape, Action<string> scan)$ void
    +NestHeadings_DeepNestingAndLength_StaysLinear(int shape) void
    +SanitizeAndRebase_FindingCode_StaysLinear(int shape) void
    +RepoLinks_ManyLinkClosersInOneParagraph_StaysLinear(int shape) void
}

```

<div id="ReleaseQueueTests-class-diagram"></div>

##### `ReleaseQueueTests` class diagram

```mermaid
classDiagram
class ReleaseQueueTests{
    -List<int> Fetched
    +Pull(long number, string? mergedAt, string? title = null, string? sha = null, string? updatedAt = null, string? author = null)$ JsonObject
    +Release(string tag, long? pr)$ JsonObject
    +NeverContained(string sha)$ bool
    +Set(params long[] numbers)$ HashSet<BigInteger>
    +List(params long[] numbers)$ List<BigInteger>
    +OrderOf(IEnumerable<JsonObject> pulls)$ Dictionary<string, int>
    +Queue(IEnumerable<JsonObject> pulls, HashSet<BigInteger> released, Func<string, bool> inCutoff, bool hasCutoff, long? trigger = null, JsonObject? triggerPull = null, Dictionary<string, int>? mainOrder = null)$ List<BigInteger>
    +Queue_UnreleasedPrs_QueuesThemOldestMergeFirst() void
    +Queue_ReleasedAndSkipReleasePrs_LeavesThemOut() void
    +Queue_DependabotMerge_FoldsItIntoTheNextRelease() void
    +Queue_DependabotPrFetchedOnItsOwn_FoldsItIn() void
    +Queue_PrsInsideTheCutoffRelease_LeavesThemOut() void
    +Queue_NoRelease_QueuesOnlyTheTriggeringPr() void
    +Queue_ListingMissedTheTriggeringPr_StillQueuesIt() void
    +Queue_ReleasedTriggeringPr_DoesNotQueueItAgain() void
    +Queue_OlderOwedPrAndManuallyTriggeredNewerOne_PutsTheOlderFirst() void
    +Queue_UnmergedPrs_LeavesThemOut() void
    +Queue_PrsMergedInTheSameSecond_FollowsTheirOrderOnMain() void
    +Queue_ListedMergeMissingFromMain_StopsTheRun() void
    +CutoffRelease_PublishedReleases_ReturnsTheNewestByVersion() void
    +CutoffRelease_NoRelease_ReturnsNull() void
    +.ctor() ReleaseQueueTests
    +ClosedPullsPage(int page) List<JsonNode?>
}

```

<div id="DetectChangesTests.Repo-class-diagram"></div>

##### `DetectChangesTests.Repo` class diagram

```mermaid
classDiagram
class Repo{
    -string Path
    -string outputs
    -string Base
    +.ctor() Repo
    +Commit(string message = "change") void
    +Output(string text = "") string
    +Dispose() void
}

```

<div id="SecurityAuditTests-class-diagram"></div>

##### `SecurityAuditTests` class diagram

```mermaid
classDiagram
class SecurityAuditTests{
    -string Repository$
    -string Planted$
    -string tmp
    -string StatusChecks$
    +Dispose() void
    +Baseline()$ JsonNode
    +Ok(string json)$ ApiResponse
    +Status(int status, string message)$ ApiResponse
}

```

<div id="SecurityAuditWorkflowTests-class-diagram"></div>

##### `SecurityAuditWorkflowTests` class diagram

```mermaid
classDiagram
class SecurityAuditWorkflowTests{
    -string WorkflowFile$
    -string AuditToken$
    +PinnedUses()$ Regex
    +WeeklyCron()$ Regex
    +Root()$ YamlMappingNode
    +Child(YamlNode node, string key)$ YamlNode?
    +Text(YamlNode node, string key)$ string
    +Map(YamlNode? node)$ Dictionary<string, string>
    +Job()$ YamlMappingNode
    +Steps()$ List<YamlMappingNode>
    +Step(string name)$ YamlMappingNode
    +Triggers_AreAWeeklyScheduleAndWorkflowDispatchOnly() void
    +Permissions_NoneAtTheTop_ReadContentsAndWriteIssuesOnTheJob() void
    +Job_RunsInTheSecurityAuditEnvironment_WithATimeoutAndOneRunAtATime() void
    +EveryAction_IsPinnedToAFullShaWithItsVersion() void
    +Checkout_KeepsNoCredentials() void
    +RunSteps_InterpolateNoExpressionAndNeverReadAToken() void
    +AuditToken_IsOnlyInTheAuditStepsEnv() void
    +TrackStep_UsesTheJobToken_AndTheAuditStepDoesNot() void
    +Workflow_HasNoPullRequestTargetOrWriteAllOrSecretsInherit() void
}

```

<div id="CheckCentralPinsTests.Stand-class-diagram"></div>

##### `CheckCentralPinsTests.Stand` class diagram

```mermaid
classDiagram
class Stand{
    -Func<string, Stat?>? Stat
    -Func<string, SafeFileHandle?>? Opened
    -Func<SafeFileHandle, FileHandleType?>? Type
    -Action<string>? Listed
    -Action<List<string>>? Sorted
    -List<SafeFileHandle> Handles
    +LStat(string path) Stat
    +Open(string path) SafeFileHandle
    +TypeOf(SafeFileHandle handle) FileHandleType
    +List(string folder) List<Entry>
    +SortedValues(IEnumerable<string> values) List<string>
}

```

<div id="SolutionWiringTests-class-diagram"></div>

##### `SolutionWiringTests` class diagram

```mermaid
classDiagram
class SolutionWiringTests{
    +TheoryData<string> ScriptTestProjects$
    +Slnx_ScriptTestProject_IsListedUnderTheTestsFolder(string project) void
    +DiscoverTestsList_RepoRoot_ListsBothScriptTestProjects() void
}

```

<div id="AuthenticationTests-class-diagram"></div>

##### `AuthenticationTests` class diagram

```mermaid
classDiagram
class AuthenticationTests{
}

```

<div id="HomeDiagnosticsTests-class-diagram"></div>

##### `HomeDiagnosticsTests` class diagram

```mermaid
classDiagram
class HomeDiagnosticsTests{
}

```

<div id="HomeStylingTests-class-diagram"></div>

##### `HomeStylingTests` class diagram

```mermaid
classDiagram
class HomeStylingTests{
}

```

<div id="NavigationTests-class-diagram"></div>

##### `NavigationTests` class diagram

```mermaid
classDiagram
class NavigationTests{
}

```

<div id="NotFoundTests-class-diagram"></div>

##### `NotFoundTests` class diagram

```mermaid
classDiagram
class NotFoundTests{
}

```

<div id="PaletteTests-class-diagram"></div>

##### `PaletteTests` class diagram

```mermaid
classDiagram
class PaletteTests{
}

```

<div id="ThemeTests-class-diagram"></div>

##### `ThemeTests` class diagram

```mermaid
classDiagram
class ThemeTests{
}

```

<div id="WebAppFixture.PendingContext-class-diagram"></div>

##### `WebAppFixture.PendingContext` class diagram

```mermaid
classDiagram
IEquatable~PendingContext~ <|-- PendingContext : implements
class PendingContext{
    +IBrowserContext Context
    +string TraceName
    +.ctor(IBrowserContext Context, string TraceName) PendingContext
}

```

<div id="WebAppCollectionDefinition-class-diagram"></div>

##### `WebAppCollectionDefinition` class diagram

```mermaid
classDiagram
class WebAppCollectionDefinition{
    -string Name$
}

```

<div id="WebAppFixture-class-diagram"></div>

##### `WebAppFixture` class diagram

```mermaid
classDiagram
class WebAppFixture{
    -TimeSpan s_installTimeout$
    -TimeSpan s_startupTimeout$
    -int MaxTraceNameLength$
    -string PlaceholderAuth0Domain$
    -string HotReloadSettingsRoute$
    -Regex s_unsafeTraceNameCharacters$
    -string s_artifactsDirectory$
    -bool _captureTraces
    -object _pendingContextsLock
    -List<PendingContext> _pendingContexts
    -int _pageSequence
    -DistributedApplication? _application
    -IPlaywright? _playwright
    -IBrowser? _browser
    -Uri? _baseAddress
    +Uri BaseAddress
    +string Auth0Domain
    +bool UsesPlaceholderAuth0
    +CreatePageAsync(CancellationToken cancellationToken) Task<WebAppPage>
    +InitializeAsync() ValueTask
    +DisposeAsync() ValueTask
    +InstallChromiumAsync()$ Task
    +ClosePendingContextAsync(PendingContext pending) ValueTask
    +TraceName() string
}

```

<div id="WebAppPage-class-diagram"></div>

##### `WebAppPage` class diagram

```mermaid
classDiagram
class WebAppPage{
    -Func<ValueTask> _closeContextAsync
    +IPage Page
    +.ctor(IPage page, Func<ValueTask> closeContextAsync) WebAppPage
    +DisposeAsync() ValueTask
}

```

<div id="AdminNavLinkTests-class-diagram"></div>

##### `AdminNavLinkTests` class diagram

```mermaid
classDiagram
class AdminNavLinkTests{
    -UiWebApplicationFactory _factory
    +.ctor(UiWebApplicationFactory factory) AdminNavLinkTests
    +GetHome_Admin_ShowsAdminLink() Task
    +GetHome_User_HidesAdminLink() Task
    +GetHome_Visitor_HidesAdminLink() Task
}

```

<div id="AdminPageTests-class-diagram"></div>

##### `AdminPageTests` class diagram

```mermaid
classDiagram
class AdminPageTests{
    -UiWebApplicationFactory _factory
    +.ctor(UiWebApplicationFactory factory) AdminPageTests
    +GetAdmin_Visitor_IsChallengedBackToAdmin() Task
    +GetAdmin_UserWithoutAdminRole_ReturnsForbiddenShowingAccessDeniedPage() Task
    +GetAdmin_Admin_ReturnsOkShowingAdminPage() Task
}

```

<div id="AccessDeniedEndpointTests-class-diagram"></div>

##### `AccessDeniedEndpointTests` class diagram

```mermaid
classDiagram
class AccessDeniedEndpointTests{
    -HttpClient _client
    +.ctor(UiWebApplicationFactory factory) AccessDeniedEndpointTests
    +GetAccessDenied_ReturnsForbiddenWithAccessDeniedText() Task
}

```

<div id="AdminPolicyTests-class-diagram"></div>

##### `AdminPolicyTests` class diagram

```mermaid
classDiagram
class AdminPolicyTests{
    -UiWebApplicationFactory _factory
    +.ctor(UiWebApplicationFactory factory) AdminPolicyTests
    +AuthorizeAsync_AdminPolicy_MatchesConfiguredRoleClaim(string? roleClaimValue, bool expectedSuccess) Task
    +AuthorizeAsync_CustomRoleClaimType_MatchesAdminPolicy() Task
    +AuthorizeAgainstAdminPolicyAsync(IServiceProvider services, string roleClaimType, string? roleClaimValue)$ Task<AuthorizationResult>
}

```

<div id="SecretLeakTests.CapturingLoggerProvider.CapturingLogger-class-diagram"></div>

##### `SecretLeakTests.CapturingLoggerProvider.CapturingLogger` class diagram

```mermaid
classDiagram
class CapturingLoggerProvider.CapturingLogger{
}

```

<div id="SecretLeakTests.CapturingLoggerProvider-class-diagram"></div>

##### `SecretLeakTests.CapturingLoggerProvider` class diagram

```mermaid
classDiagram
class CapturingLoggerProvider{
    +ConcurrentQueue<string> Messages
    +CreateLogger(string categoryName) ILogger
    +Dispose() void
    +BeginScope<TState>(TState state) IDisposable?
    +IsEnabled(LogLevel logLevel) bool
    +Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) void
}

```

<div id="CookieRedirectTests-class-diagram"></div>

##### `CookieRedirectTests` class diagram

```mermaid
classDiagram
class CookieRedirectTests{
    -UiWebApplicationFactory _factory
    +TheoryData<string, string> RedirectEvents$
    +.ctor(UiWebApplicationFactory factory) CookieRedirectTests
    +CookieRedirect_AbsoluteRedirectUri_SendsRelativeLocation(string redirectEvent, string pathBase) Task
    +CookieRedirect_RelativeRedirectUri_SendsItUnchanged(string relativeUri) Task
}

```

<div id="LoginEndpointTests-class-diagram"></div>

##### `LoginEndpointTests` class diagram

```mermaid
classDiagram
class LoginEndpointTests{
    -UiWebApplicationFactory _factory
    -HttpClient _client
    +.ctor(UiWebApplicationFactory factory) LoginEndpointTests
    +GetLogin_ChallengesAuth0WithConfiguredClientId() Task
    +GetLogin_RequestsAnAuthorizationCode() Task
    +GetLogin_LocalReturnUrl_IsPreservedInTheAuthorizeRedirect(string returnUrl) Task
    +GetLogin_NonLocalReturnUrl_IsReplacedWithRootInTheAuthorizeRedirect(string returnUrl) Task
    +UnprotectRedirectUriAsync(HttpResponseMessage response) Task<string>
}

```

<div id="LogoutEndpointTests-class-diagram"></div>

##### `LogoutEndpointTests` class diagram

```mermaid
classDiagram
class LogoutEndpointTests{
    -UiWebApplicationFactory _factory
    +.ctor(UiWebApplicationFactory factory) LogoutEndpointTests
    +AntiforgeryInputPattern()$ Regex
    +ValueAttributePattern()$ Regex
    +GetLogout_ReturnsMethodNotAllowed() Task
    +PostLogout_SignedInUserWithoutAntiforgeryToken_RedirectsToRootWithoutSigningOut() Task
    +PostLogout_WithValidAntiforgeryToken_EndsTheAuth0SessionReturningToRoot() Task
    +PostLogout_TokenFromEndedSession_RedirectsToRootWithoutSigningOut() Task
    +PostLogout_CallerWithoutSessionOrToken_RedirectsToRootWithoutSigningOut(string? header, string? value) Task
    +ShouldRedirectToRootWithoutSigningOut(HttpResponseMessage response)$ void
    +ScrapeLogoutTokenAsync(HttpClient client)$ Task<string>
}

```

<div id="NavBarTests-class-diagram"></div>

##### `NavBarTests` class diagram

```mermaid
classDiagram
class NavBarTests{
    -UiWebApplicationFactory _factory
    +.ctor(UiWebApplicationFactory factory) NavBarTests
    +GetHome_Visitor_ShowsLogInAndNoLogOutOrWelcomeText() Task
    +GetHome_User_ShowsLogOut() Task
    +GetHome_User_ShowsWelcomeWithName() Task
}

```

<div id="OptionsValidationTests-class-diagram"></div>

##### `OptionsValidationTests` class diagram

```mermaid
classDiagram
class OptionsValidationTests{
    +ValidateOnStart_MissingRequiredAuth0Setting_ThrowsOptionsValidationExceptionNamingTheSetting(string key) Task
    +ValidateOnStart_WhitespaceClientSecret_ThrowsOptionsValidationExceptionNamingTheSetting() Task
    +ValidateOnStart_Auth0DomainThatIsNotAHost_ThrowsOptionsValidationExceptionNamingTheSetting(string domain) Task
    +ValidateOnStart_EveryAuth0SettingValid_DoesNotThrow() Task
    +ServicesWith(string key, string value)$ ServiceProvider
}

```

<div id="SecretLeakTests-class-diagram"></div>

##### `SecretLeakTests` class diagram

```mermaid
classDiagram
class SecretLeakTests{
    -UiWebApplicationFactory _factory
    +.ctor(UiWebApplicationFactory factory) SecretLeakTests
    +AntiforgeryTokenPattern()$ Regex
    +VisitorAndUserJourneys_NeverExposeTheClientSecret() Task
    +Auth0Scheme_SignedIn_KeepsTokensOutOfTheCookie() void
}

```

<div id="TestAuthHandler-class-diagram"></div>

##### `TestAuthHandler` class diagram

```mermaid
classDiagram
class TestAuthHandler{
    -string SchemeName$
    -string UserHeaderName$
    -string RoleClaimHeaderName$
    +.ctor(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder) TestAuthHandler
    +HandleAuthenticateAsync() Task<AuthenticateResult>
}

```

<div id="UiWebApplicationFactory-class-diagram"></div>

##### `UiWebApplicationFactory` class diagram

```mermaid
classDiagram
class UiWebApplicationFactory{
    -string PlaceholderDomain$
    -string PlaceholderClientId$
    -string PlaceholderClientSecret$
    +ConfigureWebHost(IWebHostBuilder builder) void
}

```

<div id="AppTests-class-diagram"></div>

##### `AppTests` class diagram

```mermaid
classDiagram
class AppTests{
    -HttpClient _client
    +.ctor(UiWebApplicationFactory factory) AppTests
    +StylesheetHrefPattern()$ Regex
    +HtmlTagPattern()$ Regex
    +BodyTagPattern()$ Regex
    +MainLayoutDivPattern()$ Regex
    +WhitespacePattern()$ Regex
    +GetStylesheetUriAsync() Task<Uri>
    +GetHome_ReturnsOkWithStylesheetLink() Task
    +GetHome_ReturnsHtmlElementWithSchemeClassesAndNoDataThemeAttribute() Task
    +GetHomeHtmlWithPaletteCookieAsync(string? cookieValue) Task<string>
    +GetHome_PaletteCookieSetToRose_RendersDataPaletteRoseAttribute() Task
    +GetHome_NoCookieBlueOrUnknownPaletteValue_RendersNoDataPaletteAttribute(string? cookieValue) Task
    +GetHome_ReturnsBodyElementWithAccentBackgroundClasses() Task
    +GetHome_ReturnsMainLayoutDivWithAccentBackgroundClasses() Task
    +GetStylesheet_ReturnsCssContainingHomeOnlyUtility() Task
    +GetStylesheet_CompilesDarkUtilityUnderDataThemeAttributeAndPrefersColorScheme() Task
    +GetUnknownRoute_ReturnsNotFoundWithNotFoundPageText() Task
    +PostUnknownRoute_KeepsStatusWithoutRenderingNotFoundPage() Task
}

```

<div id="HealthEndpointsTests-class-diagram"></div>

##### `HealthEndpointsTests` class diagram

```mermaid
classDiagram
class HealthEndpointsTests{
    +GetHealthEndpoint_DevelopmentEnvironment_ReturnsOk(string path) Task
    +GetHealthEndpoint_ProductionEnvironment_ReturnsNotFound(string path) Task
}

```

<div id="TimeProviderRegistrationTests-class-diagram"></div>

##### `TimeProviderRegistrationTests` class diagram

```mermaid
classDiagram
class TimeProviderRegistrationTests{
    -UiWebApplicationFactory _factory
    +.ctor(UiWebApplicationFactory factory) TimeProviderRegistrationTests
    +Services_TimeProvider_ResolvesToSystemTimeProvider() void
}

```

<div id="BuildInfoRegistrationTests-class-diagram"></div>

##### `BuildInfoRegistrationTests` class diagram

```mermaid
classDiagram
class BuildInfoRegistrationTests{
    -UiWebApplicationFactory _factory
    +.ctor(UiWebApplicationFactory factory) BuildInfoRegistrationTests
    +Services_BuildInfo_ResolvesAsSingleton() void
}

```

<div id="PaletteEndpointTests-class-diagram"></div>

##### `PaletteEndpointTests` class diagram

```mermaid
classDiagram
class PaletteEndpointTests{
    -UiWebApplicationFactory _factory
    +.ctor(UiWebApplicationFactory factory) PaletteEndpointTests
    +AntiforgeryInputPattern()$ Regex
    +ValueAttributePattern()$ Regex
    +GetPalette_ReturnsMethodNotAllowed() Task
    +PostPalette_ValidTokenAndRose_SetsRoseCookieWithSpecAttributesAndRedirectsToReturnUrl() Task
    +PostPalette_ValidTokenAndBlue_SetsBlueCookie() Task
    +PostPalette_ValidTokenAndNonLocalReturnUrl_RedirectsToRoot() Task
    +PostPalette_UnknownValue_ReturnsProblemDetailsWithPaletteUnknownCode() Task
    +PostPalette_WithoutValidAntiforgeryToken_RedirectsToRootWithoutSettingCookie() Task
    +ShouldSetPaletteCookieMatchingSpec(HttpResponseMessage response, string expectedValue)$ void
    +ScrapeAntiforgeryTokenAsync(HttpClient client)$ Task<string>
}

```

<div id="ProfileNavLinkTests-class-diagram"></div>

##### `ProfileNavLinkTests` class diagram

```mermaid
classDiagram
class ProfileNavLinkTests{
    -UiWebApplicationFactory _factory
    +.ctor(UiWebApplicationFactory factory) ProfileNavLinkTests
    +GetHome_User_ShowsProfileLink() Task
    +GetHome_Visitor_HidesProfileLink() Task
    +NavMarkup(string html)$ string
}

```

<div id="ProfilePageTests-class-diagram"></div>

##### `ProfilePageTests` class diagram

```mermaid
classDiagram
class ProfilePageTests{
    -UiWebApplicationFactory _factory
    +.ctor(UiWebApplicationFactory factory) ProfilePageTests
    +GetProfile_Visitor_IsChallengedBackToProfile() Task
    +GetProfile_User_ReturnsOkShowingOwnClaimTypeAndValue() Task
    +GetProfile_ClaimValueContainsMarkup_RendersItAsEscapedText() Task
}

```

<div id="ThemeEndpointTests-class-diagram"></div>

##### `ThemeEndpointTests` class diagram

```mermaid
classDiagram
class ThemeEndpointTests{
    -UiWebApplicationFactory _factory
    +.ctor(UiWebApplicationFactory factory) ThemeEndpointTests
    +AntiforgeryInputPattern()$ Regex
    +ValueAttributePattern()$ Regex
    +GetTheme_ReturnsMethodNotAllowedWithAllowPost() Task
    +PostTheme_ValidTokenKnownValue_SetsCookieWithExpectedAttributesAndRedirectsToReturnUrl(string theme) Task
    +PostTheme_System_DeletesCookieAndRedirectsToReturnUrl() Task
    +PostTheme_UnknownValue_ReturnsProblemDetailsWithThemeUnknownCodeAndSetsNoCookie() Task
    +PostTheme_MissingAntiforgeryToken_RedirectsToReturnUrlWithoutSettingCookie() Task
    +PostTheme_InvalidAntiforgeryToken_RedirectsToReturnUrlWithoutSettingCookie() Task
    +PostTheme_NoFormContent_RedirectsToRootWithoutSettingCookie(string? mediaType) Task
    +PostTheme_NonLocalReturnUrl_RedirectsToRoot() Task
    +CreateNonRedirectingClient() HttpClient
    +PostThemeAsync(HttpClient client, string? token, string theme, string returnUrl)$ Task<HttpResponseMessage>
    +ScrapeAntiforgeryTokenAsync(HttpClient client)$ Task<string>
}

```

<div id="ThemeRenderingTests-class-diagram"></div>

##### `ThemeRenderingTests` class diagram

```mermaid
classDiagram
class ThemeRenderingTests{
    -UiWebApplicationFactory _factory
    +.ctor(UiWebApplicationFactory factory) ThemeRenderingTests
    +HtmlTagPattern()$ Regex
    +GetHome_ThemeCookieLightOrDark_RendersMatchingDataThemeAttribute(string cookieValue, string expectedAttribute) Task
    +GetHome_ThemeCookieSystemOrUnknown_RendersNoDataThemeAttribute(string cookieValue) Task
}

```

<div id="AdminPageTests-class-diagram"></div>

##### `AdminPageTests` class diagram

```mermaid
classDiagram
class AdminPageTests{
    +Render_Admin_ShowsAdminEyebrowAdminTitleAndLead() void
    +Render_Admin_ShowsProtectionStatTilesReadFromApplicationConstants() void
    +Render_Admin_WithRoleClaims_ShowsOneAccentBadgePerRoleClaim() void
}

```

<div id="AccessDeniedPageTests-class-diagram"></div>

##### `AccessDeniedPageTests` class diagram

```mermaid
classDiagram
class AccessDeniedPageTests{
    +Render_ShowsAccessDeniedHeading() void
    +Render_ShowsStatusCodeEyebrow() void
    +Render_ShowsLead() void
    +Render_ShowsBackToHomeLink() void
    +OnInitialized_CascadedHttpContext_SetsStatusCodeToForbidden() void
}

```

<div id="LoginDisplayTests.FakeAntiforgeryStateProvider-class-diagram"></div>

##### `LoginDisplayTests.FakeAntiforgeryStateProvider` class diagram

```mermaid
classDiagram
class FakeAntiforgeryStateProvider{
    +GetAntiforgeryToken() AntiforgeryRequestToken?
}

```

<div id="GreetingNameTests-class-diagram"></div>

##### `GreetingNameTests` class diagram

```mermaid
classDiagram
class GreetingNameTests{
    +For_User_ReturnsFirstNonEmptyOfNameNicknameAndEmail(string? name, string? nickname, string? email, string expected) void
    +For_EmailMappedToClaimTypesEmail_ReturnsEmail() void
    +For_UserWithoutAnyGreetingClaim_ReturnsNull(string? name) void
    +For_Visitor_ReturnsNull() void
    +For_NameContainsHtml_ReturnsItUnchanged() void
    +CreateUser(params (string Type, string? Value)[] claims)$ ClaimsPrincipal
}

```

<div id="LoginDisplayTests-class-diagram"></div>

##### `LoginDisplayTests` class diagram

```mermaid
classDiagram
class LoginDisplayTests{
    +.ctor() LoginDisplayTests
    +Render_Visitor_ShowsLogInLinkWithReturnUrlAndDisabledEnhancedNav() void
    +Render_Visitor_LogInPillHoverBorderStandsOutFromItsResting() void
    +Render_User_ShowsLogOutFormAndNoLogInLink() void
    +Render_VisitorOnPage_LogInLinkReturnsToTheRightPage(string relativeUri, string expectedReturnUrl) void
    +Render_User_NameClaimSet_ShowsWelcomeWithNameBeforeLogOut() void
    +Render_User_OnlyNicknameClaimSet_ShowsWelcomeWithNickname() void
    +Render_User_OnlyEmailClaimSet_ShowsWelcomeWithEmail() void
    +Render_User_EmptyOrWhitespaceClaims_AreSkipped(string name, string nickname, string email, string expectedName) void
    +Render_Visitor_ShowsNoWelcomeText() void
    +Render_User_NoUsableGreetingClaim_ShowsLogOutWithoutWelcome(string? name) void
    +Render_User_LongName_TruncatesTheGreetingAndKeepsTheFullNameInItsTitle() void
    +Render_User_NameClaimContainsHtml_ShowsNameEscaped() void
    +Render_User_NameClaimSet_IsolatesTheNamesTextDirection(string name) void
}

```

<div id="RoleClaimsTransformationTests-class-diagram"></div>

##### `RoleClaimsTransformationTests` class diagram

```mermaid
classDiagram
class RoleClaimsTransformationTests{
    -RoleClaimsTransformation _sut
    +TransformAsync_RoleClaimHoldsAdmin_AddsAdminRole(string roleClaimValue) Task
    +TransformAsync_TwoSeparateRoleClaims_AddsAdminRole() Task
    +TransformAsync_BracketedValueThatIsNotJson_TakesTheValueAsTheRole() Task
    +TransformAsync_NoRoleClaim_GrantsNoAdminRole() Task
    +TransformAsync_OnlyUserRoleClaim_GrantsNoAdminRole() Task
    +TransformAsync_CalledTwice_DoesNotDuplicateRoles() Task
    +TransformAsync_CustomRoleClaimType_IsHonouredAndDefaultTypeClaimsAreIgnored() Task
    +TransformAsync_UnauthenticatedPrincipal_GainsNoRoles() Task
    +CreateAuthenticatedPrincipal(params Claim[] claims)$ ClaimsPrincipal
}

```

<div id="HomePageTests-class-diagram"></div>

##### `HomePageTests` class diagram

```mermaid
classDiagram
class HomePageTests{
    +Render_ShowsAppNameHeadingUnderTemplateEyebrowWithTheSpecsLead() void
    +Render_Visitor_ShowsPrimaryLogInLinkToProfileWithEnhancedNavDisabled() void
    +Render_User_ShowsPrimaryYourProfileLinkToProfileWithEnhancedNavDisabled() void
    +Render_ShowsSecondaryViewOnGitHubLinkToTheRepository() void
    +Render_ShowsStatTilesForStackUiAndAuth() void
    +Render_WhatsInsideCard_ListsEachProjectWithTheSpecsText(string expectedItemText) void
    +Render_WhatsInsideCard_CarriesANeutralTemplateBadge() void
    +Render_HighlightsCard_ShowsEachBadgeWithTheSpecsTone(string label, string expectedToneClass) void
    +CardWithHeading(IRenderedComponent<HomePage> cut, string heading)$ IElement
}

```

<div id="CommitLabelTests-class-diagram"></div>

##### `CommitLabelTests` class diagram

```mermaid
classDiagram
class CommitLabelTests{
    -string Commit$
    +FromCommit_HttpsRepositoryUrl_ReturnsShortShaLinkingToFullSha(string repositoryUrl) void
    +FromCommit_NoOrNonHttpsRepositoryUrl_ReturnsShortShaWithNoLink(string repositoryUrl) void
    +FromCommit_EmptyOrShortCommit_ReturnsCommitAsIs(string commit, string expectedText, string expectedLink) void
}

```

<div id="FooterTests.FixedTimeProvider-class-diagram"></div>

##### `FooterTests.FixedTimeProvider` class diagram

```mermaid
classDiagram
class FixedTimeProvider{
}

```

<div id="FooterTests-class-diagram"></div>

##### `FooterTests` class diagram

```mermaid
classDiagram
class FooterTests{
    -string RepositoryUrl$
    -string Commit$
    +Render_ShowsAppName() void
    +Render_ShowsCopyrightWithYearFromInjectedTimeProvider(int year) void
    +Render_ReleaseValue_ShowsReleaseLabelLinkingToExpectedUrl(string release, string expectedText, string expectedLink) void
    +Render_CommitKnown_ShowsFirstSevenCharactersLinkingToFullSha() void
    +Render_CommitEmpty_HidesLastCommitItem() void
    +Render_NoRepositoryUrl_RendersValuesWithNoLinks() void
    +Render_NonHttpsRepositoryUrl_RendersValuesWithNoLinks(string repositoryUrl) void
    +Render_RepositoryUrlWithTrailingGitOrSlash_ProducesLinksWithoutThem(string repositoryUrl) void
    +GetUtcNow() DateTimeOffset
}

```

<div id="MainLayoutTests-class-diagram"></div>

##### `MainLayoutTests` class diagram

```mermaid
classDiagram
class MainLayoutTests{
    -string BodyMarkup$
    +.ctor() MainLayoutTests
    +Render_RendersBodyContent() void
    +Render_IncludesNavMenuLinkToHome() void
    +Render_ErrorUiStartsHidden() void
    +Render_ErrorUi_KeepsDataNosnippetAndCarriesSpecAmberRootClassesWithNoFlexClass() void
    +Render_ErrorUi_InnerRowHoldsMessageReloadLinkAndDismissButton() void
}

```

<div id="NavMenuTests-class-diagram"></div>

##### `NavMenuTests` class diagram

```mermaid
classDiagram
class NavMenuTests{
    -string ThemeFormSelector$
    -string MobileMenuSelector$
    -string PaletteFormSelector$
    +Render_BrandLink_IsBaseRelativeAndShowsAriaHiddenLetterTileBeforeAppName() void
    +Render_Visitor_MenuListsOnlyHomeBaseRelative(string menuSelector) void
    +Render_User_MenuAddsProfileBaseRelativeButNotAdmin(string menuSelector) void
    +Render_Admin_MenuAddsAdminBaseRelative(string menuSelector) void
    +Render_DesktopNav_CarriesHiddenAndMdFlexClasses() void
    +Render_MobileMenu_DetailsCarriesMdHiddenClass() void
    +Render_OnHomePage_HomeLinkInDesktopNavIsActiveWithAccentClasses() void
    +Render_DesktopNav_RendersThemeControlNotInMobileLayout() void
    +Render_MobileMenu_RendersThemeControlInMobileLayout() void
    +Render_DesktopNav_RendersPaletteMenuAfterThemeControl() void
    +Render_MobileMenu_RendersPaletteMenuAfterThemeControl() void
    +AssertLink(IElement container, string text, string expectedHref)$ void
    +AssertLinkAbsent(IElement container, string text)$ void
}

```

<div id="ReconnectModalTests-class-diagram"></div>

##### `ReconnectModalTests` class diagram

```mermaid
classDiagram
class ReconnectModalTests{
    -string[] CardSectionClasses$
    -string[] PrimaryButtonClasses$
    +ReadReconnectModalCss()$ string
    +Render_Dialog_KeepsIdAndDataNosnippetAttribute() void
    +Render_Dialog_HasCardSectionClasses() void
    +Render_Dialog_HasBackdropClass() void
    +Render_RetryButton_IsPlainButtonWithPrimaryClassesIdAndVisibilityClass() void
    +Render_ResumeButton_IsPlainButtonWithPrimaryClassesIdAndVisibilityClasses() void
    +Render_MessageParagraph_KeepsVisibilityClassAndText(string visibleClass, string expectedText) void
    +Render_RepeatedAttemptParagraph_KeepsVisibilityClassTextAndSecondsSpan() void
    +RazorCss_HoldsNoColourFontSpacingBorderOrShadowDeclaration() void
    +Render_SpinnerRings_OnlyAnimateUnderMotionSafe() void
    +Render_SpinnerRings_UseAccentBorderColour() void
}

```

<div id="ReleaseLabelTests-class-diagram"></div>

##### `ReleaseLabelTests` class diagram

```mermaid
classDiagram
class ReleaseLabelTests{
    -string RepositoryUrl$
    +FromDescribe_DescribeOutput_ReturnsExpectedLabelAndLink(string describeOutput, string expectedText, string expectedLink) void
    +FromDescribe_EmptyOrGitSuffixedRepositoryUrl_ReturnsExpectedLink(string describeOutput, string repositoryUrl, string expectedText, string expectedLink) void
    +FromDescribe_NonHttpsRepositoryUrl_ReturnsLabelWithNoLink(string describeOutput, string repositoryUrl, string expectedText) void
    +FromDescribe_TrailingSlashRepositoryUrl_ReturnsLinkWithoutIt() void
}

```

<div id="ErrorTests-class-diagram"></div>

##### `ErrorTests` class diagram

```mermaid
classDiagram
class ErrorTests{
    -IHostEnvironment _environment
    +.ctor() ErrorTests
    +Render_ShowsStatusCodeEyebrow() void
    +Render_ShowsTitle() void
    +Render_ShowsLead() void
    +Render_ShowsBackToHomeLink() void
    +Render_WithRequestId_ShowsRequestIdBadge() void
    +Render_WithoutRequestId_DoesNotShowRequestIdBadge() void
    +Render_InDevelopment_ShowsDevelopmentModeCard() void
    +Render_InProduction_DoesNotShowDevelopmentModeCard() void
}

```

<div id="NotFoundTests-class-diagram"></div>

##### `NotFoundTests` class diagram

```mermaid
classDiagram
class NotFoundTests{
    +Render_ShowsPageNotFoundHeading() void
    +Render_ShowsStatusCodeEyebrow() void
    +Render_ShowsLead() void
    +Render_ShowsBackToHomeLink() void
}

```

<div id="PaletteMenuTests.FakeAntiforgeryStateProvider-class-diagram"></div>

##### `PaletteMenuTests.FakeAntiforgeryStateProvider` class diagram

```mermaid
classDiagram
class FakeAntiforgeryStateProvider{
    +GetAntiforgeryToken() AntiforgeryRequestToken?
}

```

<div id="PaletteExtensionsTests-class-diagram"></div>

##### `PaletteExtensionsTests` class diagram

```mermaid
classDiagram
class PaletteExtensionsTests{
    +TheoryData<string, Palette> LowercaseNameToHue$
    +TheoryData<Palette> AllHues$
    +TheoryData<Palette> AllHuesExceptBlue$
    +LowercaseName(Palette hue)$ string
    +FromCookie_KnownLowercaseName_ReturnsThatHue(string cookieValue, Palette expected) void
    +FromCookie_NullEmptyWrongCaseOrUnknownValue_ReturnsBlue(string? cookieValue) void
    +ToCookieValue_EachHue_ReturnsLowercaseNameAndRoundTripsThroughFromCookie(Palette hue) void
    +ToDataPalette_Blue_ReturnsNull() void
    +ToDataPalette_NonBlueHue_ReturnsLowercaseNameAndRoundTripsThroughFromCookie(Palette hue) void
    +SwatchClass_EachHue_ReturnsBgHue500Class(Palette hue) void
    +Default_ReturnsBlue() void
}

```

<div id="PaletteMenuTests-class-diagram"></div>

##### `PaletteMenuTests` class diagram

```mermaid
classDiagram
class PaletteMenuTests{
    -string[] HueNames$
    -string[] HueValues$
    +.ctor() PaletteMenuTests
    +Render_Default_RendersSingleFormWithPostMethodDataEnhanceAndBaseRelativeAction() void
    +Render_Default_IncludesAntiforgeryToken() void
    +Render_OnPage_ReturnUrlHiddenFieldHoldsCurrentPathAndQuery(string relativeUri, string expectedReturnUrl) void
    +Render_Default_Has17SubmitButtonsNamedPaletteWithHueValuesInEnumOrder() void
    +Render_Default_ButtonAccessibleNamesAreHueNamesInEnumOrder() void
    +Render_Default_EachButtonHasAriaHiddenSwatchWithHueBackgroundClass() void
    +Render_WithPaletteCookie_MarksMatchingTilePressedAndOthersNot(string? cookieValue, string expectedCurrent) void
    +Render_NoCookie_BlueTileIsPressed() void
    +Render_Desktop_SummaryLabelledPaletteAndCurrentHueShowsItsSwatch(string? cookieValue, string expectedHueName, string expectedHueValue) void
    +Render_Desktop_PanelKeepsWhiteBackgroundAndDarkSlateBackground() void
    +Render_Mobile_FormSitsOnAWhiteAndDarkSlatePanel() void
    +Render_Desktop_SummaryUsesAccentBorderNoSlateSurfaceAndMutedText() void
    +Render_Desktop_WrapsFormInDetails() void
    +Render_Mobile_NoDetailsAndHeadingReadsPalette() void
}

```

<div id="SetPaletteCommandValidatorTests-class-diagram"></div>

##### `SetPaletteCommandValidatorTests` class diagram

```mermaid
classDiagram
class SetPaletteCommandValidatorTests{
    -SetPaletteCommandValidator _sut
    +TheoryData<string> ValidPaletteNames$
    +Validate_EachOfTheSeventeenHueNames_Succeeds(string value) void
    +Validate_UnknownEmptyOrMissingValue_FailsWithPaletteUnknownCode(string? value) void
    +Validate_InvalidValue_ErrorMessageDoesNotEchoThePostedValue() void
}

```

<div id="SetPaletteHandlerTests-class-diagram"></div>

##### `SetPaletteHandlerTests` class diagram

```mermaid
classDiagram
class SetPaletteHandlerTests{
    -IValidator<SetPaletteCommand> _validator
    -SetPaletteHandler _sut
    +TheoryData<string, Palette> ValidValues$
    +.ctor() SetPaletteHandlerTests
    +Handle_ValidatorAccepts_ReturnsSuccessfulResultWithMatchingPalette(string value, Palette expected) void
    +Handle_ValidatorRejects_ReturnsFailedResultWithValidationErrorAndPaletteUnknownDetails() void
}

```

<div id="ProfilePageTests-class-diagram"></div>

##### `ProfilePageTests` class diagram

```mermaid
classDiagram
class ProfilePageTests{
    +Render_User_ShowsUserEyebrowProfileTitleAndSpecLead() void
    +Render_User_TableHeaderHasAccentBackgroundAndText() void
    +Render_User_ShowsOneTableRowPerClaim() void
    +Render_User_ClaimTypeCellHasFontMonoTextXsBreakAllClasses() void
    +Render_User_ClaimValueCellHasWrapAnywhereClass() void
}

```

<div id="LocalReturnUrlTests-class-diagram"></div>

##### `LocalReturnUrlTests` class diagram

```mermaid
classDiagram
class LocalReturnUrlTests{
    +OrRoot_LocalPath_ReturnsUnchanged(string returnUrl) void
    +OrRoot_NonLocalPath_ReturnsRoot(string? returnUrl) void
    +OrRoot_NonAsciiLocalPath_ReturnsItPercentEncoded() void
}

```

<div id="BadgeTests-class-diagram"></div>

##### `BadgeTests` class diagram

```mermaid
classDiagram
class BadgeTests{
    +Render_ChildContent_RendersText() void
    +Render_Tone_AppliesTheTonesDistinguishingClass(BadgeTone tone, string distinguishingClass) void
    +Render_ClassParameter_AppearsAfterComponentsOwnClasses() void
    +Render_UnmatchedAttribute_ReachesRootElement() void
}

```

<div id="ButtonTests-class-diagram"></div>

##### `ButtonTests` class diagram

```mermaid
classDiagram
class ButtonTests{
    +Render_ChildContent_RendersText() void
    +Render_HrefUnset_RendersButtonWithTypeButton() void
    +Render_HrefSet_RendersAnchorWithHref() void
    +Render_TypeOverride_OverridesTheDefaultButtonType() void
    +Render_Kind_AppliesTheKindsDistinguishingClass(ButtonKind kind, string distinguishingClass) void
    +Render_ClassParameter_AppearsAfterComponentsOwnClasses() void
    +Render_UnmatchedAttribute_ReachesRootElement() void
    +Render_HrefSetWithClassParameter_AppearsAfterAnchorsOwnClasses() void
    +Render_HrefSetWithUnmatchedAttribute_ReachesAnchor() void
}

```

<div id="CardTests-class-diagram"></div>

##### `CardTests` class diagram

```mermaid
classDiagram
class CardTests{
    +Render_ChildContent_RendersBody() void
    +Render_TitleAndActionsSet_RendersTitleRowBeforeBody() void
    +Render_ActionsSetWithoutTitle_RendersTitleRow() void
    +Render_TitleAndActionsUnset_RendersNoTitleRow() void
    +Render_Size_AppliesTheSizesDistinguishingClass(CardSize size, string distinguishingClass) void
    +Render_ClassParameter_AppearsAfterComponentsOwnClasses() void
    +Render_UnmatchedAttribute_ReachesRootElement() void
}

```

<div id="PageHeaderTests-class-diagram"></div>

##### `PageHeaderTests` class diagram

```mermaid
classDiagram
class PageHeaderTests{
    +Render_Title_RendersHeading() void
    +Render_EyebrowSet_RendersEyebrowPill() void
    +Render_EyebrowSet_EyebrowPillHasAccentBackgroundAndText() void
    +Render_Title_HeadingHasGradientTextFillClasses() void
    +Render_EyebrowUnset_RendersNoEyebrowPill() void
    +Render_Eyebrow_AddsTopMarginToHeadingOnlyAfterEyebrow(bool eyebrowSet) void
    +Render_LeadSet_RendersLeadParagraph() void
    +Render_LeadUnset_RendersNoLeadParagraph() void
    +Render_ChildContentSet_RendersActionsRow() void
    +Render_ClassParameter_AppearsAfterComponentsOwnClasses() void
    +Render_UnmatchedAttribute_ReachesRootElement() void
}

```

<div id="StatTileTests-class-diagram"></div>

##### `StatTileTests` class diagram

```mermaid
classDiagram
class StatTileTests{
    +Render_LabelAndValue_RendersDtAndDd() void
    +Render_LabelAndValue_TileHasAccentLeftBorderAndBackground() void
    +Render_LabelAndValue_LabelHasSlateTextClasses() void
    +Render_LabelAndValue_ValueHasAccentTextClasses() void
    +Render_ClassParameter_AppearsAfterComponentsOwnClasses() void
    +Render_UnmatchedAttribute_ReachesRootElement() void
}

```

<div id="AppTailwindCssTests-class-diagram"></div>

##### `AppTailwindCssTests` class diagram

```mermaid
classDiagram
class AppTailwindCssTests{
    -string[] HuesWithAccent500AtStop600$
    -string[] HuesWithAccent500AtStop700$
    -int[] AccentStops$
    +DataPaletteRulePattern()$ Regex
    +RootRulePattern()$ Regex
    +DarkScrollbarColorBlockPattern()$ Regex
    +ReadAppTailwindCss()$ string
    +ExpectedSourceStop(string hue, int destStop)$ int
    +ExtractDataPaletteRuleBody(string css, string hue)$ string
    +AppTailwindCss_ContainsAccentThemeBlockMappedToBlue() void
    +AppTailwindCss_ContainsCustomDarkVariantForDataThemeAndPrefersColorScheme() void
    +AppTailwindCss_KeepsExistingH1FocusRule() void
    +AppTailwindCss_EachHueExceptBlue_HasDataPaletteRuleSettingAllElevenAccentStops(string hue) void
    +AppTailwindCss_Blue_HasNoDataPaletteRule() void
    +AppTailwindCss_ContainsRootAccentColorAndLightScrollbarColor() void
    +AppTailwindCss_ContainsDarkScrollbarColorUnderDarkVariant() void
}

```

<div id="ThemeControlTests.FakeAntiforgeryStateProvider-class-diagram"></div>

##### `ThemeControlTests.FakeAntiforgeryStateProvider` class diagram

```mermaid
classDiagram
class FakeAntiforgeryStateProvider{
    +GetAntiforgeryToken() AntiforgeryRequestToken?
}

```

<div id="SetThemeCommandValidatorTests-class-diagram"></div>

##### `SetThemeCommandValidatorTests` class diagram

```mermaid
classDiagram
class SetThemeCommandValidatorTests{
    -SetThemeCommandValidator _sut
    +Validate_AcceptedValue_IsValid(string value) void
    +Validate_UnknownEmptyOrMissingValue_FailsWithThemeUnknownErrorCode(string? value) void
}

```

<div id="SetThemeHandlerTests-class-diagram"></div>

##### `SetThemeHandlerTests` class diagram

```mermaid
classDiagram
class SetThemeHandlerTests{
    -IValidator<SetThemeCommand> _validator
    -SetThemeHandler _sut
    +.ctor() SetThemeHandlerTests
    +Handle_ValidCommand_ReturnsSuccessfulResultWithMatchingTheme(string value, Theme expected) void
    +Handle_InvalidCommand_ReturnsFailedResultWithValidationErrorCodeAndThemeUnknownDetails() void
}

```

<div id="ThemeControlTests-class-diagram"></div>

##### `ThemeControlTests` class diagram

```mermaid
classDiagram
class ThemeControlTests{
    +.ctor() ThemeControlTests
    +Render_Default_RendersSingleFormWithPostMethodDataEnhanceAndBaseRelativeAction() void
    +Render_Default_IncludesAntiforgeryToken() void
    +Render_OnPage_ReturnUrlHiddenFieldHoldsCurrentPathAndQuery(string relativeUri, string expectedReturnUrl) void
    +Render_Default_FormHasGroupRoleAndThemeAriaLabel() void
    +Render_Default_HasThreeSubmitButtonsNamedThemeWithValuesLightDarkSystemInOrder() void
    +Render_Default_ButtonAccessibleNamesAreLightDarkSystemInOrder() void
    +Render_WithThemeCookie_MarksMatchingButtonPressedAndAccentedAndOthersNot(string? cookieValue, string expectedCurrent) void
    +Render_Desktop_ButtonNamesAreSrOnly() void
    +Render_Mobile_ButtonNamesAreVisibleAndFormIsGridColumns3() void
}

```

<div id="ThemeExtensionsTests-class-diagram"></div>

##### `ThemeExtensionsTests` class diagram

```mermaid
classDiagram
class ThemeExtensionsTests{
    +FromCookie_LightOrDark_ReturnsMatchingTheme(string value, Theme expected) void
    +FromCookie_NullEmptyWrongCaseOrUnknownValue_ReturnsSystem(string? value) void
    +ToDataTheme_EachTheme_ReturnsLowercaseNameOrNullForSystem(Theme theme, string? expected) void
}

```

<div id="RepositoryFiles-class-diagram"></div>

##### `RepositoryFiles` class diagram

```mermaid
classDiagram
class RepositoryFiles{
    +ReadAllText(params string[] pathFromRepositoryRoot)$ string
    +FindRepositoryRoot()$ string
}

```

*This file is maintained by a bot.*

<!-- markdownlint-restore -->

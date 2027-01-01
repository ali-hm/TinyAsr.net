# Research

The SDK and Speakers include only their respective JSON catalogs as managed
resources in standard packages. TinyLID references the SDK. Model packages
used a transitive build target to copy weights into consumer output. Retire
that target and the model aliases. Preserve the native libraries and both
catalogs so the existing verified runtime downloads work.

NuGet.org supports [unlisting](https://learn.microsoft.com/en-us/nuget/nuget-org/policies/deleting-packages)
with exact-version restoration. Existing public releases are outside this build change.

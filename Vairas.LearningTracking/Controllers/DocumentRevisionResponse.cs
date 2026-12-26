using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Vairas.LearningTracking.Business;
using Vairas.LearningTracking.Configuration.Options;
using Vairas.LearningTracking.Integrations;

namespace Vairas.LearningTracking.Controllers;

/// <summary>Current owner watermark; never a release authorization.</summary>
public sealed record DocumentRevisionResponse(long DependencyRevision);

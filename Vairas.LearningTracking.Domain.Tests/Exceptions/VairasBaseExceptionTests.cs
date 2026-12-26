namespace Vairas.LearningTracking.Domain.Tests.Exceptions;

[TestFixture, Category("Unit")]
public sealed class VairasBaseExceptionTests
{
    private static readonly FailureReason Reason = new("SYNTHETIC_REASON", "A synthetic reason.");

    private static readonly Func<FailureReason, Exception?, VairasBaseException>[] Kinds =
    [
        (reason, inner) => new BadRequestException(reason, inner),
        (reason, inner) => new UnauthorizedException(reason, inner),
        (reason, inner) => new ForbiddenException(reason, inner),
        (reason, inner) => new NotFoundException(reason, inner),
        (reason, inner) => new ConflictException(reason, inner),
        (reason, inner) => new UnprocessableEntityException(reason, inner),
        (reason, inner) => new ServiceUnavailableException(reason, inner),
    ];

    [Test]
    public void A_refusal_of_every_kind_keeps_its_reason_and_shows_the_sentence_of_the_reason()
    {
        foreach (var create in Kinds)
        {
            var refusal = create(Reason, null);

            Assert.Multiple(() =>
            {
                Assert.That(refusal.Reason, Is.SameAs(Reason));
                Assert.That(refusal.Message, Is.EqualTo("A synthetic reason."));
                Assert.That(refusal.InnerException, Is.Null);
            });
        }
    }

    [Test]
    public void A_refusal_of_every_kind_keeps_the_failure_that_caused_it()
    {
        var cause = new TimeoutException();

        foreach (var create in Kinds)
        {
            Assert.That(create(Reason, cause).InnerException, Is.SameAs(cause));
        }
    }

    [Test]
    public void Two_reasons_with_the_same_code_and_sentence_are_equal()
    {
        Assert.That(new FailureReason("SYNTHETIC_REASON", "A synthetic reason."), Is.EqualTo(Reason));
    }

    [Test]
    public void A_broken_rule_of_the_journal_names_its_code()
    {
        var violation = new RuleViolation("DURATION_EXPLANATION_REQUIRED");

        Assert.Multiple(() =>
        {
            Assert.That(violation.Code, Is.EqualTo("DURATION_EXPLANATION_REQUIRED"));
            Assert.That(violation.Message, Is.EqualTo("DURATION_EXPLANATION_REQUIRED"));
        });
    }
}

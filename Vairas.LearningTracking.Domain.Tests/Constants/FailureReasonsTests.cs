namespace Vairas.LearningTracking.Domain.Tests.Constants;

/// <summary>
/// The codes of the reasons are answered on the internal routes and stored by the services that call them, so the
/// vocabulary as a whole has rules of its own.
/// </summary>
[TestFixture, Category("Unit")]
public sealed partial class FailureReasonsTests
{
    private static readonly FailureReason[] Reasons = typeof(FailureReasons)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => field.GetValue(null))
        .OfType<FailureReason>()
        .ToArray();

    [Test]
    public void Every_field_of_the_vocabulary_is_a_reason()
    {
        var fields = typeof(FailureReasons).GetFields(BindingFlags.Public | BindingFlags.Static);

        Assert.Multiple(() =>
        {
            Assert.That(Reasons, Is.Not.Empty);
            Assert.That(fields, Has.Length.EqualTo(Reasons.Length));
        });
    }

    [Test]
    public void No_two_reasons_share_a_code()
    {
        var repeated = Reasons
            .GroupBy(reason => reason.Code)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key);

        Assert.That(repeated, Is.Empty);
    }

    [Test]
    public void Every_code_is_written_in_capitals_with_underscores()
    {
        var malformed = Reasons.Select(reason => reason.Code).Where(code => !CodeForm().IsMatch(code));

        Assert.That(malformed, Is.Empty);
    }

    [Test]
    public void Every_reason_has_a_sentence_a_person_can_read()
    {
        var unfinished = Reasons
            .Where(reason => string.IsNullOrWhiteSpace(reason.Message) || !reason.Message.EndsWith('.'))
            .Select(reason => reason.Code);

        Assert.That(unfinished, Is.Empty);
    }

    [Test]
    public void A_refusal_of_an_owner_keeps_the_code_of_the_owner()
    {
        var reason = FailureReasons.ReportedByOwner("LESSON_SLOT_TAKEN");

        Assert.Multiple(() =>
        {
            Assert.That(reason.Code, Is.EqualTo("LESSON_SLOT_TAKEN"));
            Assert.That(reason.Message, Is.EqualTo("The service that owns this data refused the operation."));
        });
    }

    [Test]
    public void A_refusal_of_an_owner_keeps_what_the_owner_said_about_it()
    {
        var reason = FailureReasons.ReportedByOwner("LESSON_SLOT_TAKEN", "The slot is taken by another lesson.");

        Assert.That(reason.Message, Is.EqualTo("The slot is taken by another lesson."));
    }

    /// <summary>
    /// On the public routes a refusal carries the sentence and not the code, and the web client recognises these three
    /// by their sentence: it offers the existing record, reads the lesson again, names the roster. A new wording has
    /// to be made in the web client (core/problem-messages.ts, learningReasons) at the same time.
    /// </summary>
    [Test]
    public void The_sentences_the_web_client_acts_on_keep_their_wording()
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                FailureReasons.TheoryRecordExists.Message,
                Is.EqualTo("This lesson already has a theory record. Correct that record instead.")
            );
            Assert.That(
                FailureReasons.SourceStale.Message,
                Is.EqualTo("The lesson changed after it was verified. Verify the lesson again.")
            );
            Assert.That(
                FailureReasons.RosterMismatch.Message,
                Is.EqualTo("The submitted learners differ from the group roster of this lesson.")
            );
        });
    }

    [GeneratedRegex("^[A-Z][A-Z0-9_]*$")]
    private static partial Regex CodeForm();
}

using System.Globalization;
using Lantern.Core;
using Lantern.Domain;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The window speaks one language (v1.8).
/// </summary>
/// <remarks>
/// <para>
/// Every string the window writes is English, and <c>docs/ui-design/Chat window — redesign@1x.png</c> - which is
/// the contract for what the window says - is English too. What was not pinned was the machine: the day divider and
/// the clock were formatted with <see cref="CultureInfo.CurrentCulture"/>, so on a Chinese Windows the divider of an
/// English conversation came out as 星期六, 28 十一月. Two languages on one card, in writing the person running the
/// program never chose.
/// </para>
/// <para>
/// The conversation itself is a different matter and is deliberately left alone: what people typed arrives whole,
/// in whatever language they typed it, and a window that rewrote it would be editing other people's messages.
/// </para>
/// </remarks>
public sealed class OneLanguageTests
{
    /// <summary>
    /// The window's own words do not change with the machine they run on.
    /// </summary>
    [Fact]
    public void TheWindowSaysTheSameWordsWhereverItRuns()
    {
        var machine = OtherLanguage();

        if (machine is null)
        {
            // No other language to compare against on this machine: the claim still has to hold for the culture
            // that is here, so the rest of the test runs unchanged.
            machine = CultureInfo.CurrentCulture;
        }

        var previous = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = machine;

            var divider = TranscriptStyle.Day(new DateTime(2026, 11, 28, 2, 36, 0));
            var clock = TranscriptStyle.HeadlineClock(new TextMessage("Amira", "Room 1", "hi", sentAt: new DateTime(2026, 11, 28, 14, 5, 0)));

            Assert.True(
                divider == "Saturday, 28 November",
                $"the day divider on a {machine.DisplayName} machine reads \"{divider}\" while every other word in the window is English");

            Assert.True(
                clock == "14:05",
                $"the clock reads \"{clock}\" on a {machine.DisplayName} machine");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>
    /// What the window wrote into the conversation is English, even when the machine it is running on is not.
    /// </summary>
    [Fact]
    public void TheConversationTheWindowWritesIsInOneLanguage()
    {
        var machine = OtherLanguage();
        var previous = CultureInfo.CurrentCulture;

        // The window is opened on a machine whose language is not English, because that is the situation the claim
        // is about - and without asking for it the test would pass on an English machine for the wrong reason.
        Sta.Run(() =>
        {
            if (machine is not null)
            {
                CultureInfo.CurrentCulture = machine;
            }

            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            form.Show();
            Rooms(form).SelectedIndex = 0;

            service.SimulateIncoming(new TextMessage("Amira", "Room 1", "the results are in"));

            var chat = (RichTextBox)form.Controls.Find("rtbChat", true)[0];
            var divider = chat.Lines.FirstOrDefault(line => line.Contains(",", StringComparison.Ordinal)) ?? string.Empty;

            Assert.True(
                divider.Length > 0 && divider.All(character => character < 128),
                $"the divider the window wrote reads \"{divider}\" on a {(machine ?? CultureInfo.CurrentCulture).DisplayName} machine: the window's own words are English whatever the machine's language is");
        });

        CultureInfo.CurrentCulture = previous;
    }

    /// <summary>
    /// A message in another language arrives exactly as it was typed.
    /// </summary>
    /// <remarks>
    /// The other half of the rule, and the reason the fix is a pinned culture rather than a filter: the window
    /// belongs to one language, the people talking in it do not.
    /// </remarks>
    [Fact]
    public void WhatPeopleTypeArrivesInTheLanguageItWasTypedIn()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            form.Show();
            Rooms(form).SelectedIndex = 0;

            service.SimulateIncoming(new TextMessage("Amira", "Room 1", "Xin chào 已连接"));

            var chat = (RichTextBox)form.Controls.Find("rtbChat", true)[0];

            Assert.True(
                chat.Text.Contains("Xin chào", StringComparison.Ordinal) && chat.Text.Contains("已连接", StringComparison.Ordinal),
                $"the conversation lost what somebody typed: [{chat.Text.Replace('\n', ' ')}]");
        });
    }

    /// <summary>
    /// The window puts its own language on the thread it starts on.
    /// </summary>
    [Fact]
    public void TheWindowChoosesItsOwnFormatting()
    {
        var previous = CultureInfo.CurrentCulture;

        try
        {
            var machine = OtherLanguage() ?? CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = machine;

            Ui.ApplyCulture();

            var formatted = new DateTime(2026, 5, 21).ToString("dddd, d MMMM", CultureInfo.CurrentCulture);

            Assert.True(
                formatted == "Thursday, 21 May",
                $"after the window had chosen its own formatting a date still read \"{formatted}\"");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>A culture whose words are not English, if this machine has one.</summary>
    private static CultureInfo? OtherLanguage()
    {
        foreach (var name in new[] { "zh-CN", "vi-VN", "ru-RU", "fr-FR" })
        {
            try
            {
                var candidate = CultureInfo.GetCultureInfo(name);

                if (candidate.DateTimeFormat.DayNames[0] != "Sunday")
                {
                    return candidate;
                }
            }
            catch (CultureNotFoundException)
            {
                // This machine does not know that language; try the next one.
            }
        }

        return null;
    }

    private static ListBox Rooms(Control form) => (ListBox)form.Controls.Find("lstRooms", true)[0];
}

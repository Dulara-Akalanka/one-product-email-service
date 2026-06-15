using System.Text;
using MailService.Core.Models;
using MailService.Core.Sending;
using Microsoft.Graph.Models;
using Xunit;

namespace MailService.Core.Tests;

public class MessageBuilderTests
{
    [Fact]
    public void Build_MapsRecipients_SubjectAndHtmlBody()
    {
        var request = new SendMailRequest
        {
            Subject = "Hello",
            Body = "<p>Hi</p>",
            IsHtml = true,
            To = { new MailRecipient { Address = "to@example.com", Name = "To" } },
            Cc = { new MailRecipient { Address = "cc@example.com" } },
            Bcc = { new MailRecipient { Address = "bcc@example.com" } },
        };

        var message = MessageBuilder.Build(request);

        Assert.Equal("Hello", message.Subject);
        Assert.Equal(BodyType.Html, message.Body!.ContentType);
        Assert.Equal("to@example.com", Assert.Single(message.ToRecipients!).EmailAddress!.Address);
        Assert.Equal("cc@example.com", Assert.Single(message.CcRecipients!).EmailAddress!.Address);
        Assert.Equal("bcc@example.com", Assert.Single(message.BccRecipients!).EmailAddress!.Address);
    }

    [Fact]
    public void Build_PlainText_WhenIsHtmlFalse()
    {
        var request = new SendMailRequest { Subject = "s", Body = "text", IsHtml = false };

        var message = MessageBuilder.Build(request);

        Assert.Equal(BodyType.Text, message.Body!.ContentType);
    }

    [Fact]
    public void Build_DecodesBase64Attachments()
    {
        var bytes = Encoding.UTF8.GetBytes("file-content");
        var request = new SendMailRequest
        {
            Subject = "s",
            To = { new MailRecipient { Address = "to@example.com" } },
            Attachments =
            {
                new MailAttachment
                {
                    FileName = "report.txt",
                    ContentType = "text/plain",
                    ContentBase64 = Convert.ToBase64String(bytes),
                },
            },
        };

        var message = MessageBuilder.Build(request);

        var attachment = Assert.IsType<FileAttachment>(Assert.Single(message.Attachments!));
        Assert.Equal("report.txt", attachment.Name);
        Assert.Equal("text/plain", attachment.ContentType);
        Assert.Equal(bytes, attachment.ContentBytes);
    }

    [Fact]
    public void Build_SkipsBlankRecipientAddresses()
    {
        var request = new SendMailRequest
        {
            Subject = "s",
            To =
            {
                new MailRecipient { Address = "to@example.com" },
                new MailRecipient { Address = "  " },
            },
        };

        var message = MessageBuilder.Build(request);

        Assert.Single(message.ToRecipients!);
    }
}

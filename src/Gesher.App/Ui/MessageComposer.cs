using System.Text;
using Gesher.App.Localization;
using Gesher.App.Presentation;

namespace Gesher.App.Ui;

internal static class MessageComposer
{
    // MAP body limit, in UTF-8 bytes (BMessageWriter.MaxBodyBytes).
    private const int MaxBytes = 2048;

    internal static void Present(Gtk.Widget parent, string displayName, string recipient, Func<string, Task<bool>> send)
    {
        Adw.Dialog dialog = Adw.Dialog.New();
        dialog.SetTitle(UiText.T("msg.compose_title"));
        dialog.SetContentWidth(448);
        dialog.SetContentHeight(360);

        Adw.ToolbarView toolbar = Adw.ToolbarView.New();
        toolbar.AddTopBar(Adw.HeaderBar.New());
        Gtk.Box content = Gtk.Box.New(Gtk.Orientation.Vertical, 14);
        content.SetMarginStart(20);
        content.SetMarginEnd(20);
        content.SetMarginTop(6);
        content.SetMarginBottom(18);
        toolbar.SetContent(content);
        dialog.SetChild(toolbar);

        Gtk.Box contact = Gtk.Box.New(Gtk.Orientation.Horizontal, 12);
        contact.Append(Adw.Avatar.New(42, displayName, true));
        Gtk.Box identity = Gtk.Box.New(Gtk.Orientation.Vertical, 2);
        identity.SetValign(Gtk.Align.Center);
        identity.SetHexpand(true);
        string formatted = ContactListPresenter.DisplayNumber(recipient);
        identity.Append(ContactLabel(displayName == recipient ? formatted : displayName, "heading"));
        if (displayName != recipient)
        {
            identity.Append(ContactLabel(formatted, "dim-label"));
        }

        contact.Append(identity);
        Gtk.Label channel = Gtk.Label.New("SMS");
        channel.AddCssClass("caption");
        channel.AddCssClass("dim-label");
        contact.Append(channel);
        content.Append(contact);

        Gtk.TextView editor = Gtk.TextView.New();
        editor.SetWrapMode(Gtk.WrapMode.WordChar);
        editor.SetAcceptsTab(false);
        editor.SetTopMargin(12);
        editor.SetBottomMargin(12);
        editor.SetLeftMargin(14);
        editor.SetRightMargin(14);
        Gtk.TextBuffer buffer = editor.GetBuffer();
        Gtk.ScrolledWindow scroll = Gtk.ScrolledWindow.New();
        scroll.SetPolicy(Gtk.PolicyType.Never, Gtk.PolicyType.External);
        scroll.SetChild(editor);
        Gtk.Overlay card = Gtk.Overlay.New();
        card.SetVexpand(true);
        card.AddCssClass("card");
        card.SetOverflow(Gtk.Overflow.Hidden);
        card.SetChild(scroll);
        Gtk.Label hint = Gtk.Label.New(UiText.T("msg.compose_placeholder"));
        hint.SetHalign(Gtk.Align.Start);
        hint.SetValign(Gtk.Align.Start);
        hint.SetMarginStart(14);
        hint.SetMarginTop(12);
        hint.SetCanTarget(false);
        hint.AddCssClass("dim-label");
        card.AddOverlay(hint);
        content.Append(card);

        Gtk.Box footer = Gtk.Box.New(Gtk.Orientation.Horizontal, 8);
        Gtk.MenuButton emoji = Gtk.MenuButton.New();
        emoji.SetIconName("emoji-people-symbolic");
        emoji.AddCssClass("flat");
        emoji.AddCssClass("circular");
        A11y.IconButton(emoji, UiText.T("msg.emoji"));
        Gtk.EmojiChooser picker = Gtk.EmojiChooser.New();
        emoji.SetPopover(picker);
        picker.OnEmojiPicked += (_, args) =>
        {
            buffer.DeleteSelection(true, true);
            buffer.InsertAtCursor(args.Text, -1);
            editor.GrabFocus();
        };
        footer.Append(emoji);

        Gtk.Label status = Gtk.Label.New(string.Empty);
        status.SetHexpand(true);
        status.SetXalign(0);
        status.SetWrap(true);
        status.AddCssClass("caption");
        footer.Append(status);
        Gtk.Button submit = Gtk.Button.NewWithLabel(UiText.T("msg.send"));
        submit.AddCssClass("suggested-action");
        submit.AddCssClass("pill");
        submit.Sensitive = false;
        footer.Append(submit);
        content.Append(footer);

        buffer.OnChanged += (_, _) =>
        {
            string text = buffer.Text ?? string.Empty;
            int size = Encoding.UTF8.GetByteCount(text.Trim());
            hint.Visible = text.Length == 0;
            submit.Sensitive = size is > 0 and <= MaxBytes;
            status.SetText(size > MaxBytes ? UiText.T("msg.limit") : string.Empty);
        };

        submit.OnClicked += async (_, _) =>
        {
            if (!submit.Sensitive)
            {
                return;
            }

            string body = buffer.Text ?? string.Empty;
            submit.Sensitive = false;
            editor.SetEditable(false);
            emoji.Sensitive = false;
            status.SetText(UiText.T("msg.sending"));
            bool sent;
            try
            {
                sent = await send(body);
            }
            catch (Exception)
            {
                sent = false;
            }

            if (sent)
            {
                dialog.ForceClose();
                return;
            }

            editor.SetEditable(true);
            emoji.Sensitive = true;
            submit.Sensitive = true;
            status.SetText(UiText.T("msg.send_failed_title"));
            status.SetTooltipText(UiText.T("msg.send_failed_body"));
            editor.GrabFocus();
        };

        dialog.SetFocus(editor);
        dialog.Present(parent);
    }

    private static Gtk.Label ContactLabel(string text, string style)
    {
        Gtk.Label label = Gtk.Label.New(text);
        label.SetXalign(0);
        label.SetEllipsize(Pango.EllipsizeMode.End);
        label.AddCssClass(style);
        return label;
    }
}

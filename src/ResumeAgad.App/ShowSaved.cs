using System.Collections.ObjectModel;

namespace ResumeAgad.App;

/// <summary>Makes what a form shows match the saved information after undo or redo.</summary>
public static class ShowSaved
{
    /// <summary>Shows a saved thing's texts in the boxes that were made from them.</summary>
    public static void Show<T>(this IReadOnlyList<TextField> fields, IReadOnlyList<SavedText<T>> texts, T saved)
    {
        foreach (var (field, text) in fields.Zip(texts))
            field.Show(text.Read(saved));
    }

    /// <summary>Adds, removes and moves forms to match a saved list. Forms that stay are kept, so the user does not lose their place.</summary>
    public static void Show<TForm, TSaved>(
        this ObservableCollection<TForm> forms,
        IReadOnlyList<TSaved> saved,
        Func<TForm, TSaved, bool> isFormFor,
        Action<TForm, TSaved> show,
        Func<TSaved, TForm> create)
    {
        foreach (var form in forms.Where(form => !saved.Any(item => isFormFor(form, item))).ToList())
            forms.Remove(form);

        for (var place = 0; place < saved.Count; place++)
        {
            var item = saved[place];
            if (forms.FirstOrDefault(form => isFormFor(form, item)) is not { } form)
            {
                forms.Insert(place, create(item));
                continue;
            }

            show(form, item);
            if (forms.IndexOf(form) is var index && index != place)
                forms.Move(index, place);
        }
    }
}

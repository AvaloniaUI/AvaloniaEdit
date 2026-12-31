using AvaloniaEdit.Document;
using System.Collections.Generic;

namespace AvaloniaEdit.Folding;

public interface IFoldingStrategy
{
    IEnumerable<NewFolding> CreateNewFoldings(TextDocument document, out int firstErrorOffset);
}
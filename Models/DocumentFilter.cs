namespace SchulApp.Models;

/// <summary>Status filter for the overview of all documents.</summary>
public enum DocumentFilter
{
    All,
    Open,
    Submitted,
    Overdue
}

/// <summary>Sort order for the overview of all documents.</summary>
public enum DocumentSortOrder
{
    DueDate,
    Title,
    Subject
}

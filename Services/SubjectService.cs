using SchulApp.DataAccess;
using SchulApp.Dtos;
using SchulApp.Models;

namespace SchulApp.Services;

/// <summary>
/// Business logic around subjects: rules and workflow control.
/// Knows only the interface IRepository from the data access layer; the
/// mapping to DTOs is done by the SubjectMapper.
/// </summary>
public class SubjectService
{
    public const int MaxNameLength = 50;
    public const int MaxTeacherLength = 50;

    public const string MessageNameMissing = "Gib zuerst einen Fachnamen ein.";
    public const string MessageSubjectNotFound = "Dieses Fach gibt es nicht mehr.";

    private readonly IRepository<Subject> _repository;
    private readonly IRepository<Document> _documentRepository;

    public SubjectService(IRepository<Subject> repository, IRepository<Document> documentRepository)
    {
        _repository = repository;
        _documentRepository = documentRepository;
    }

    /// <summary>
    /// All subjects alphabetically, as DTOs for display. The list shows how many
    /// documents a subject has, so every subject gets its documents assigned first.
    /// </summary>
    public List<SubjectDto> GetAll()
    {
        List<Subject> subjects = _repository.GetAll();
        List<Document> documents = _documentRepository.GetAll();

        foreach (Subject subject in subjects)
        {
            subject.Documents = documents
                .Where(document => document.SubjectId == subject.Id)
                .ToList();
        }

        return subjects.Select(SubjectMapper.ToDto).ToList();
    }

    /// <summary>
    /// Creates a new subject.
    /// Rules: the name must not be empty, not too long and must be unique. It is
    /// stored in upper case, so "Mathe" and "mathe" are the same subject "MATHE";
    /// the teacher is optional but limited in length.
    /// </summary>
    /// <returns>The id of the new subject.</returns>
    /// <exception cref="ValidationException">If one of the rules is violated.</exception>
    public int Add(string name, string? teacher)
    {
        var subject = new Subject
        {
            Name = ValidateName(name, exceptId: 0),
            Teacher = ValidateTeacher(teacher),
            CreatedAt = DateTime.Now.ToString(Subject.CreatedAtFormat)
        };

        _repository.Add(subject);
        return subject.Id;
    }

    /// <summary>
    /// Changes name and teacher of an existing subject. Same rules as for
    /// <see cref="Add"/>; the subject itself does not count as a duplicate, so
    /// saving it again under its own name is allowed.
    /// </summary>
    /// <exception cref="ValidationException">If a rule is violated or the subject no longer exists.</exception>
    public void Update(int subjectId, string name, string? teacher)
    {
        Subject subject = _repository.GetById(subjectId)
                          ?? throw new ValidationException(MessageSubjectNotFound);

        // Check all rules first, then change the entity - so it is never half changed.
        string validName = ValidateName(name, exceptId: subjectId);
        string validTeacher = ValidateTeacher(teacher);

        subject.Name = validName;
        subject.Teacher = validTeacher;

        _repository.Update(subject);
    }

    /// <summary>Deletes a subject together with its documents.</summary>
    public void Delete(int subjectId)
    {
        _repository.Delete(subjectId);
    }

    /// <returns>The name as it is stored: trimmed and in upper case.</returns>
    private string ValidateName(string? name, int exceptId)
    {
        string normalizedName = Subject.NormalizeName(name);

        if (normalizedName.Length == 0)
            throw new ValidationException(MessageNameMissing);

        if (normalizedName.Length > MaxNameLength)
            throw new ValidationException($"Der Fachname darf höchstens {MaxNameLength} Zeichen lang sein.");

        if (NameExists(normalizedName, exceptId))
            throw new ValidationException($"Das Fach \"{normalizedName}\" gibt es bereits.");

        return normalizedName;
    }

    /// <summary>
    /// Names are stored in upper case, so a plain comparison is enough - the
    /// database answers it (WHERE). The subject with the id exceptId does not
    /// count - it may keep its own name when edited.
    /// </summary>
    private bool NameExists(string normalizedName, int exceptId)
    {
        return _repository.Find(subject => subject.Name == normalizedName && subject.Id != exceptId).Count > 0;
    }

    /// <returns>The trimmed teacher, or an empty text.</returns>
    private static string ValidateTeacher(string? teacher)
    {
        string trimmed = teacher?.Trim() ?? string.Empty;

        if (trimmed.Length > MaxTeacherLength)
            throw new ValidationException($"Die Lehrperson darf höchstens {MaxTeacherLength} Zeichen lang sein.");

        return trimmed;
    }
}

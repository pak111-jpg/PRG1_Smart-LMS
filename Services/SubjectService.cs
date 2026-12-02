using SchulApp.DataAccess;
using SchulApp.Dtos;
using SchulApp.Models;

namespace SchulApp.Services;

/// <summary>
/// Business logic around subjects: rules and workflow control.
/// Knows only the interface ISubjectRepository from the data access layer; the
/// mapping to DTOs is done by the SubjectMapper.
/// </summary>
public class SubjectService
{
    private readonly ISubjectRepository _repository;

    public SubjectService(ISubjectRepository repository)
    {
        _repository = repository;
    }

    /// <summary>All subjects alphabetically, as DTOs for display.</summary>
    public List<SubjectDto> GetAll()
    {
        return _repository.GetAllWithDocuments()
            .Select(SubjectMapper.ToDto)
            .ToList();
    }

    /// <summary>
    /// Creates a new subject.
    /// Rules: the name must not be empty and must be unique.
    /// </summary>
    /// <returns>The id of the new subject.</returns>
    /// <exception cref="ValidationException">If one of the rules is violated.</exception>
    public int Add(string name, string teacher)
    {
        name = name.Trim();

        if (name.Length == 0)
            throw new ValidationException("Gib zuerst einen Fachnamen ein.");

        if (_repository.NameExists(name))
            throw new ValidationException($"Das Fach \"{name}\" gibt es bereits.");

        var subject = new Subject
        {
            Name = name,
            Teacher = teacher.Trim(),
            CreatedAt = DateTime.Now.ToString(Subject.CreatedAtFormat)
        };

        _repository.Add(subject);
        return subject.Id;
    }

    /// <summary>Deletes a subject together with its documents.</summary>
    public void Delete(int subjectId)
    {
        _repository.Delete(subjectId);
    }
}

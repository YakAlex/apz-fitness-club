using AutoMapper;
using FitnessClub.Domain.Membership;
using FitnessClub.Domain.Training;

namespace FitnessClub.Application.Common.Mapping;

// Value Object -> string
public sealed class ValueObjectsProfile : Profile
{
    public ValueObjectsProfile()
    {
        CreateMap<PersonName, string>().ConvertUsing(n => n.Value);
        CreateMap<Email, string>().ConvertUsing(e => e.Value);
        CreateMap<ClassTitle, string>().ConvertUsing(t => t.Value);
    }
}

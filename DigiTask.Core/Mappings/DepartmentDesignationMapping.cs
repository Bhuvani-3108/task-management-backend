using DigiTask.Core.Enum;

namespace DigiTask.Core.Mappings
{
    public static class DepartmentDesignationMapping
    {
        public static readonly Dictionary<DepartmentType, List<DesignationType>> Mapping =
            new()
            {
                {
                    DepartmentType.SoftwareDevelopment,
                    new List<DesignationType>
                    {
                        DesignationType.SeniorSoftwareDeveloper,
                        DesignationType.JuniorSoftwareDeveloper,
                        DesignationType.Tester
                    }
                },

                {
                    DepartmentType.CreativeTeam,
                    new List<DesignationType>
                    {
                        DesignationType.UIUXDesigner,
                        DesignationType.GraphicDesigner,
                        DesignationType.VideoEditor
                    }
                },

                {
                    DepartmentType.DigitalMarketing,
                    new List<DesignationType>
                    {
                        DesignationType.SocialMediaManager,
                        DesignationType.Executive
                    }
                },

                {
                    DepartmentType.SalesAndMarketing,
                    new List<DesignationType>
                    {
                        DesignationType.BusinessDevelopmentManager,
                        DesignationType.BusinessExecutive,
                        DesignationType.Telecaller
                    }
                },

                {
                    DepartmentType.Accounts,
                    new List<DesignationType>
                    {
                        DesignationType.Accountant
                    }
                }
            };
    }
}
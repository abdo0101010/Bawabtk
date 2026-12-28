namespace CleanArchitecture.Core.Entites.Courses.Results
{
    /// <summary>
    /// The numbers the homepage shows. Every one of them is counted from the database: there is no
    /// success rate or pass rate here, because nothing in the data could back one.
    /// </summary>
    public class PublicStats
    {
        /// <summary>Courses a teacher published and a visitor can actually buy.</summary>
        public int PublishedCourses { get; set; }

        /// <summary>Student accounts.</summary>
        public int Students { get; set; }

        /// <summary>Teacher accounts (assistants are not counted here).</summary>
        public int Teachers { get; set; }

        /// <summary>Lessons inside published courses.</summary>
        public int Lessons { get; set; }
    }
}

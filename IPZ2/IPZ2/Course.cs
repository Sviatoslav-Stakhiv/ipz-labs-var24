namespace IPZ2
{
    public class Course
    {
        private string? _courseName;
        private string? _teacherName;

        public string? CourseName
        {
            get { return _courseName; }
            set { _courseName = value; }
        }

        public string? TeacherName
        {
            get { return _teacherName; }
            set { _teacherName = value; }
        }

        public int Credits { get; set; }
    }
}
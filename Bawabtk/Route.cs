namespace Bawabtk
{
    public class Route
    {
        public static class ParentRoutes {
            public const string BaseUrl = "/Parent";
            public const string MyChildren = BaseUrl + "/Me/Children";
            public const string MyPassword = BaseUrl + "/Me/Password";
            public const string ReadById = BaseUrl + "/{ParentId}";
            public const string Create = BaseUrl + "/Create";
            public const string Delete = BaseUrl + "/{ParentId}";
            public const string Update = BaseUrl + "/{ParentId}";


        }

        public static class PublicRoutes
        {
            public const string BaseUrl = "/Public";
            public const string Courses = BaseUrl + "/Courses";
            public const string CourseById = Courses + "/{CourseId}";
            public const string Stats = BaseUrl + "/Stats";
            public const string Preview = Courses + "/{CourseId}/Preview";
        }

        public static class StudentRoutes
        {
            public const string BaseUrl = "/Student";
            public const string Delete = BaseUrl + "/{StudentId}";
            public const string ReadById = BaseUrl + "/{StudentId}";
            public const string Update = BaseUrl + "/{StudentId}";
            public const string Create = BaseUrl + "/Create";
            public const string UpdateStudentParentId = ParentRoutes.BaseUrl + ReadById;
            public const string ReadStudentByParentId = ParentRoutes.ReadById + "/{StudentId}";
        }
        public static class ProgressRoutes
        {
            public const string LessonProgress = CourseLessoneRoutes.ReadById + "/Progress";
            public const string CourseProgress = CourseRoutes.ReadById + "/Progress";
            public const string CourseStudentsProgress = CourseProgress + "/Students";
        }
        public static class PaymentRoutes
        {
            public const string BaseUrl = "/Payment";
            public const string Checkout = BaseUrl + "/Checkout";
            public const string Callback = BaseUrl + "/Callback";
            public const string FailedCallback = BaseUrl + "/Callback/Failed";
            public const string MySubscriptions = BaseUrl + "/Subscriptions";
            public const string MyInvoices = BaseUrl + "/MyInvoices";
            public const string Reconcile = BaseUrl + "/{PaymentId}/Reconcile";
            public const string Policy = BaseUrl + "/Policy";
            public const string Log = BaseUrl + "/Log";
        }
        public static class TeacherPhotoRoutes
        {
            public const string BaseUrl = "/Teacher";
            public const string Photo = BaseUrl + "/Photo";
        }
        public static class userRoutes
        {
            public const string BaseUrl = "/User";
            public const string Login = BaseUrl+"/Login";
            public const string Me = BaseUrl + "/Me";
            public const string MyPassword = BaseUrl + "/Me/Password";
        }
        public static class AttendanceRoutes
        {
            public const string BaseUrl = "/Attendance";
            public const string ScanBarcode = BaseUrl + "/Scan";
            public const string Sessions = BaseUrl + "/Sessions";
            public const string Log = BaseUrl + "/Log";
            public const string OpenSession = BaseUrl + "/Sessions/Open";
            public const string CloseSession = BaseUrl + "/Sessions/{SessionId}/Close";
        }
        public static class CourseRoutes
        {
            public const string BaseUrl = "/Course";
            public const string Delete = BaseUrl + "/{CourseId}";
            public const string ReadById = BaseUrl + "/{CourseId}";
            public const string Update = BaseUrl + "/{CourseId}";
            public const string Create = BaseUrl + "/Create";
        }
        public static class CourseModuleRoutes
        {
            public const string BaseUrl = "/CourseModule";
            public const string Delete = BaseUrl + "/{CourseModuleId}";
            public const string ReadById = BaseUrl + "/{CourseModuleId}";
            public const string Update = BaseUrl + "/{CourseModuleId}";
            public const string Create = BaseUrl + "/Create";
            public const string UpdateCourseId = CourseRoutes.BaseUrl + ReadById;
            public const string ReadSingleCoursemoduleByCourseId = CourseRoutes.ReadById + "/{CourseModuleId}";
        }
        public static class CourseLessoneRoutes
        {
            public const string BaseUrl = "/CourseLesson";
            public const string Delete = BaseUrl + "/{CourseLessonId}";
            public const string ReadById = BaseUrl + "/{CourseLessonId}";
            public const string Update = BaseUrl + "/{CourseLessonId}";
            public const string Create = BaseUrl + "/Create";
            public const string UpdateCourseModuleId = CourseModuleRoutes.ReadById + ReadById;
            public const string ReadSingleCourseLessonByCoursemoduleId = CourseModuleRoutes.ReadById + "/{CourseLessonId}";
        }
        public static class ExamRoutes
        {
            public const string BaseUrl = "/Exam";
            public const string Delete = BaseUrl + "/{ExamId}";
            
            public const string ReadById = BaseUrl + "/{ExamId}";
            public const string Update = BaseUrl + "/{ExamId}";
            public const string Create = BaseUrl + "/Create";

        }
        public static class QuestionRoutes
        {
            public const string BaseUrl = "/Question";
            public const string Delete = BaseUrl + "/{QuestionId}";
            public const string ReadById = BaseUrl + "/{QuestionId}";
            public const string Update = BaseUrl + "/{QuestionId}";
            public const string Create = BaseUrl + "/Create";
            public const string UpdateExamId = ExamRoutes.ReadById + ReadById;
            public const string ReadSingleQuestionByExamId = ExamRoutes.ReadById + "/{QuestionId}";
        }
        public static class QuestionOptionRoutes
        {
            public const string BaseUrl = "/QuestionOption";
            public const string Delete = BaseUrl + "/{OptionId}";
            public const string ReadById = BaseUrl + "/{OptionId}";
            public const string Update = BaseUrl + "/{OptionId}";
            public const string Create = BaseUrl + "/Create";
            public const string UpdateQuestionId = QuestionRoutes.ReadById + ReadById;
            public const string ReadSingleQuestionOptionByQuestionId = QuestionRoutes.ReadById + "/{OptionId}";
        }

        public static class StaffRoutes
        {
            public const string BaseUrl = "/Staff";
            public const string List = BaseUrl;
            public const string Create = BaseUrl + "/Create";
            public const string Permissions = BaseUrl + "/Permissions";
            public const string Active = BaseUrl + "/Active";
            public const string Audit = BaseUrl + "/Audit";
            public const string Delete = BaseUrl + "/{UserId}";
        }

        public static class AdminRoutes
        {
            public const string BaseUrl = "/Admin";
            public const string Teachers = BaseUrl + "/Teachers";
            public const string Staff = BaseUrl + "/Staff";
            public const string StaffActive = Staff + "/{UserId}/Active";
            public const string StaffPermissions = Staff + "/{UserId}/Permissions";
            public const string TeacherActive = BaseUrl + "/Teachers/{UserId}/Active";
            public const string Payments = BaseUrl + "/Payments";
            public const string Settings = BaseUrl + "/Settings";
            public const string Audit = BaseUrl + "/Audit";
        }

        public static class ExamSubmissionRoutes
        {
            public const string BaseUrl = ExamRoutes.BaseUrl;
            public const string Submit = BaseUrl + "/Submit";
        }

        public static class ExamResultRoutes
        {
            public const string BaseUrl = "/ExamResult";
            public const string Delete = BaseUrl + "/{ExamResultId}";
            public const string ReadById = BaseUrl + "/{ExamResultId}";
            public const string Update = BaseUrl + "/{ExamResultId}";
            public const string Create = BaseUrl + "/Create";
          
        }

    }
}

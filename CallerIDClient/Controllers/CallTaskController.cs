using CallerIDEntities;
using Microsoft.Build.Utilities;
using Microsoft.Graph.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Http;
using System.Web.Http.Cors;
using System.Windows;
using System.Windows.Navigation;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;
namespace CallerIDClient.Controllers
{
    [EnableCors(origins: "*", headers: "*", methods: "*")]
    public class CallTaskController : ApiController
    {


        [HttpGet]
        [Route("Status")]
        public string Status()
        {
            // This method can be used to check if the server is idle or to keep the connection alive.
            return "Server is Active";
        }


        [HttpGet]
        [Route("SignIn")]
        public SignedInUserData SignIn(string username, string password)
        {

            //  var ss = CallSpeetchToText.GetTextFromWavFile("C:\\Users\\liakos\\AppData\\Local\\arionsoftware\\callcrm\\30b3dfb0bac347f995383bff9aa02916.wav");

            username = username?.Trim()?.ToLower();

            using (var database = App.database.NewDBContext())
            {
                var user = database.Users.Where(x => x.UserName == username.ToLower() && x.Password == password).FirstOrDefault();
                return new SignedInUserData() { UserID = user?.Id.ToString(), UserName = user?.UserName };
            }


        }

        [HttpGet]
        [Route("TypeMetaData")]
        public DataImportMetadata GetDataImportMetadata(string name)
        {

            /*
             * {"CallerTask":{"ExcelFilePath":"F:\\UserProfileData\\Downloads\\INPUT_ΤΗΛΕΦΨΝΗΤΡΙΑ Α.xlsm","TypeProperties":[{"Ignore":false,"ImageResourceName":null,"ImportData":null,"PropertyName":"TaskName","ColumnName":"Επωνυμία","IsMapped":false},{"Ignore":false,"ImageResourceName":null,"ImportData":null,"PropertyName":"TaskDescription","ColumnName":"Επωνυμία","IsMapped":false},{"Ignore":false,"ImageResourceName":null,"ImportData":null,"PropertyName":"ImportDate","ColumnName":"7ήμερο","IsMapped":false},{"Ignore":false,"ImageResourceName":null,"ImportData":null,"PropertyName":"Phone","ColumnName":"Τηλέφωνο1","IsMapped":false},{"Ignore":false,"ImageResourceName":null,"ImportData":null,"PropertyName":"MobilePhone","ColumnName":"Κινητό","IsMapped":false},{"Ignore":false,"ImageResourceName":null,"ImportData":null,"PropertyName":"ExtraPhone","ColumnName":"Τηλέφωνο2","IsMapped":false},{"Ignore":false,"ImageResourceName":null,"ImportData":null,"PropertyName":"ContactName","ColumnName":"Επωνυμία","IsMapped":false},{"Ignore":false,"ImageResourceName":null,"ImportData":null,"PropertyName":"User","ColumnName":null,"IsMapped":false}],"DynamicProperties":[{"Ignore":false,"ImageResourceName":null,"ImportData":null,"PropertyName":"Πινακίδα","ColumnName":"Πινακίδα","IsMapped":false}],"TypeAssemblyQualifiedName":"CallerIDEntities.CallerTask, CallerIDEntities, Version=1.1.1.35383, Culture=neutral, PublicKeyToken=null"}}
             * */
            return SipClientSettings.Current.GetDataImportMetadata(name);
        }

        [HttpGet]
        [Route("AuthCode/{authCode}")]
        public string AuthCode(string authCode)
        {

            return "{}";
        }





        [HttpPost]
        [Route("TypeMetaData")]
        public void PutDataImportMetadata(string name, [FromBody] DataImportMetadata dataImportMetadata)
        {
            SipClientSettings.Current.SetDataImportMetadata(name, dataImportMetadata);
        }


        [Route("UserTasks")]
        public UserTasksResponse GetUserTasks(string userID, string forDate)
        {
            ReleaseTasks(userID);
            lock (App.database)
            {
                using (var database = App.database.NewDBContext())
                {

                    try
                    {
                        int id = int.Parse(userID);
                        var user = database.Users.Where(x => x.Id == id).FirstOrDefault();


                        if (user != null)
                        {
                            
                            try
                            {

                                DateTime.TryParse(forDate, out DateTime fromDate);
                                DateTime tillDate = fromDate.AddDays(1);

                                var pendingTasks = database.CallerTask.Where(p => p.CallUID == null);

                                int totalPendingTasks = pendingTasks.Count();

                                DateTime? firstPendingTaskDate = pendingTasks.Min(p => (DateTime?)p.DueDate);



                                //var tasks = database.CallerTask.Where(x => x.User.Id == user.Id && x.CallUID == null).ToList();
                                var tasks = database.CallerTask.Where(x => x.User.Id == user.Id && x.CallUID == null && (x.DueDate >= fromDate.Date && x.DueDate < tillDate)).OrderBy(x => x.ImportDate).ToList();
                                if (tasks.Count < 10)
                                {

                                    var unassignedTasks = (from task in database.CallerTask
                                                           where task.User == null && task.CallUID == null && task.DueDate == fromDate
                                                           orderby task.ImportDate
                                                           select task).ToList().Take(10 - tasks.Count).ToList();





                                    foreach (var unassignedTask in unassignedTasks)
                                    {
                                        unassignedTask.User = user;
                                        database.CallerTask.AddOrUpdate(unassignedTask);
                                        tasks.Add(unassignedTask);
                                    }
                                    if (tasks.Count > 0)
                                        database.SaveChanges();
                                    //return tasks;
                                    return new UserTasksResponse
                                    {
                                        Tasks = tasks,
                                        TotalPendingTasks = totalPendingTasks,
                                        FirstPendingTaskDate = firstPendingTaskDate
                                    };
                                }
                                else
                                    // return tasks;
                                    return new UserTasksResponse
                                    {
                                        Tasks = tasks,
                                        TotalPendingTasks = totalPendingTasks,
                                        FirstPendingTaskDate = firstPendingTaskDate
                                    };



                            }
                            catch (Exception error)
                            {

                            }



                        }

                    }
                    catch (Exception error)
                    {

                        throw;
                    }
                }
            }
            //return null;
            return new UserTasksResponse
            {
                Tasks = new List<CallerIDEntities.CallerTask>(),
                TotalPendingTasks = 0,
                FirstPendingTaskDate = null
            };
        }



        [HttpGet]
        [Route("SignUp")]
        public bool SignUp(string username, string password)
        {
            using (var database = App.database.NewDBContext())
            {

                username = username?.Trim()?.ToLower();


                var count = database.Users.Count(x => x.UserName == username);
                if (count > 0)
                {


                    (App.Current as App).KeepLogFile($"{DateTime.Now}: User already exists: {username} Count={count}\r\n");
                    return false;

                }


                var user = database.Users.Where(x => x.UserName == username.ToLower()).FirstOrDefault();

                if (user == null)
                {
                    //MessageBox.Show($"Αυτό το μήνυμα δεν πρέπει να το βλέπετε. Καλέστε άμεσα = {username}");
                    (App.Current as App).KeepLogFile($"{DateTime.Now}: INSERTING {username}\r\n" + $"{Environment.StackTrace}\r\n\r\n");
                    user = new CallerIDEntities.User();
                    user.Password = password;
                    user.UserName = username;
                    database.Users.Add(user);

                    database.SaveChanges();
                    return true;
                }
                else
                    return false;
            }
            // Logic to sign out the user, if needed
        }

        [HttpGet]

        [Route("SignOut")]
        public bool SignOut(string userID)
        {
            //if (username?.Length < 3)
            //    return false;

            int id = 0;

            int.TryParse(userID, out id);
            using (var database = App.database.NewDBContext())
            {

                var user = database.Users.Where(x => x.Id == id).FirstOrDefault();
                if ((user != null))
                {

                    var tasks = database.CallerTask.Where(x => x.User.Id == user.Id).ToList();
                    foreach (var task in tasks)
                    {
                        task.User = null;
                        database.CallerTask.AddOrUpdate(task);
                    }
                    database.SaveChanges();


                    return true;
                }
                else
                    return false;
            }
        }
        [HttpPost]

        public void Post([FromBody] string value)
        {
            // LogText = value;
            // System.Diagnostics. Console.WriteLine(value);
            // System.Diagnostics. Console.WriteLine("LogText: " + LogText);
        }



        [HttpGet]
        [Route("IncommingCall")]
        public CallerIDEntities.CallerTask IncommingCall(string callingNumber)
        {
            try
            {
                using (var database = App.database.NewDBContext())
                {


                    // var callerTask = database.CallerTask.Where(x => (x.Phone == callingNumber || x.MobilePhone == callingNumber || x.ExtraPhone == callingNumber) && x.CallUID == null).FirstOrDefault();

                    // New to get all tasks for the calling number, even if they are completed but taskdate is bigger than today
                    var callerTask = database.CallerTask.Where(x => (x.Phone == callingNumber || x.MobilePhone == callingNumber || x.ExtraPhone == callingNumber) && (x.TaskDate > DateTime.Today || x.CallUID == null)).FirstOrDefault();

                    (App.Current as App).KeepLogFile($"callingNumber : {callingNumber} CallUID : -{callerTask?.CallUID}- taskDate : -{callerTask?.TaskDate}-");

                    if (callerTask == null)
                        return null;
                    (App.Current as App).KeepLogFile($"callerTask: ");

                    //return callerTask;
                    return new CallerTask
                    {
                        Id = callerTask.Id,
                        TaskDate = callerTask.TaskDate,
                        Phone = callerTask.Phone,
                        MobilePhone = callerTask.MobilePhone,
                        ExtraPhone = callerTask.ExtraPhone,
                        ContactName = callerTask.ContactName,
                        Identity = callerTask.Identity,
                        TaskUID = callerTask.TaskUID,
                        CallUID = callerTask.CallUID,
                        User = callerTask.User,
                        Description = callerTask.Description,
                        Type = callerTask.Type,
                        ImportDate = callerTask.ImportDate,
                        DueDate = callerTask.DueDate


                    };


                }
            }
            catch (Exception error)
            {

                throw;
            }

        }


        [HttpGet]
        [Route("SkipTask")]
        public List<CallerIDEntities.CallerTask> SkipTask(int taskID)
        {
            using (var database = App.database.NewDBContext())
            {

                var callerTask = database.CallerTask.Where(x => x.Id == taskID).FirstOrDefault();
                var user = callerTask?.User;
                var lastTaskDate = database.CallerTask.OrderByDescending(x => x.ImportDate).Take(1).FirstOrDefault()?.ImportDate;
                if (lastTaskDate == null)
                    callerTask.ImportDate = DateTime.UtcNow + TimeSpan.FromMinutes(0.5);
                else
                    callerTask.ImportDate = lastTaskDate.Value + TimeSpan.FromMinutes(0.5);
                callerTask.User = null;
                database.CallerTask.AddOrUpdate(callerTask);
                database.SaveChanges();


                if (user != null)
                {
                    //var tasks = database.CallerTask.Where(x => x.User.Id == user.Id && x.CallUID == null).ToList();
                    var tasks = database.CallerTask.Where(x => x.User.Id == user.Id && x.CallUID == null).OrderBy(x => x.ImportDate).ToList();
                    if (tasks.Count < 10)
                    {

                        var unassignedTasks = (from task in database.CallerTask
                                               where task.User == null && task.CallUID == null
                                               orderby task.ImportDate
                                               select task).ToList().Take(10 - tasks.Count).ToList();





                        foreach (var unassignedTask in unassignedTasks)
                        {
                            unassignedTask.User = user;
                            database.CallerTask.AddOrUpdate(unassignedTask);
                            tasks.Add(unassignedTask);
                        }
                        database.SaveChanges();
                    }

                    return tasks;
                }
                return new List<CallerIDEntities.CallerTask>();
            }



        }

        [HttpGet]
        [Route("ReleaseTasks")]
        public bool ReleaseTasks(string userID)
        {
            int id;

            if (!int.TryParse(userID, out id))
                return false;

            using (var database = App.database.NewDBContext())
            {
                var tasks = database.CallerTask
                    .Where(x =>
                        x.User != null &&
                        x.User.Id == id &&
                        x.CallUID == null)
                    .ToList();

                foreach (var task in tasks)
                {
                    task.User = null;
                    task.User_Id = null;

                    //database.CallerTask.AddOrUpdate(task);
                }

                database.SaveChanges();

                return true;
            }

        }

        [HttpGet]
        [Route("TaskCompleted")]
        public List<CallerIDEntities.CallerTask> TaskCompleted(int taskID, string callUID)
        {
            using (var database = App.database.NewDBContext())
            {

                var callerTask = database.CallerTask.Where(x => x.Id == taskID).FirstOrDefault();

                callerTask.CallUID = callUID;
                database.CallerTask.AddOrUpdate(callerTask);
                database.SaveChanges();

                var user = callerTask.User;
                if (user != null)
                {
                    var tasks = database.CallerTask.Where(x => x.User.Id == user.Id && x.CallUID == null).ToList();
                    if (tasks.Count < 10)
                    {

                        var unassignedTasks = (from task in database.CallerTask
                                               where task.User == null && task.CallUID == null
                                               orderby task.ImportDate
                                               select task).ToList().Take(10 - tasks.Count).ToList();





                        foreach (var unassignedTask in unassignedTasks)
                        {
                            unassignedTask.User = user;
                            database.CallerTask.AddOrUpdate(unassignedTask);
                            tasks.Add(unassignedTask);
                        }
                        database.SaveChanges();
                    }

                    return tasks;
                }
                return new List<CallerIDEntities.CallerTask>();



            }

        }
    }

    public class SignedInUserData
    {
        public string UserID { get; set; }
        public string UserName { get; set; }
        public List<CallerIDEntities.CallerTask> Tasks { get; set; }
    }
    public class UserTasksResponse
    {
        public List<CallerIDEntities.CallerTask> Tasks { get; set; }
        public int TotalPendingTasks { get; set; }
        public DateTime? FirstPendingTaskDate { get; set; }
    }
}

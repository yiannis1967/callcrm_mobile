using CallerIDEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CallerIDEntitiesDemo
{
    internal class Program
    {
        static void Main(string[] args)
        {

            EF6CodeConfig.SQLServer = @".\SQLExpress";
            EF6CodeConfig.SQLServerUserName = "sa";
            EF6CodeConfig.SQLServerPassword = "arionsapwd";
            var callerIdContext = new CallerID_DB();




            var callingPersons = callerIdContext.CallingPersonSet.Where(x => x.Name == "mitsos").ToList();
            //var calls = callingPersons[0].Calls;

            //callingPersons[0].Calls.Add(new Call() { CallingNumber = "2104171902" });

            //var callingPerson = new CallingPerson() { Name = "mitsos" };
            //callingPerson.Calls.Add(new Call() { CallingNumber = "2104171901", Notes = "Bla bla bla" });

            //callerIdContext.CallingPersonSet.Add(callingPerson);
            //callerIdContext.SaveChanges();



            //var phonenumber = new PhoneNumber() { Number="2104171901"};
            //var callingPerson = new CallingPerson() { Name = "yiannis" };
            //callingPerson.PhoneNumbers.Add(phonenumber);
            //callerIdContext.CallingPersonSet.Add(callingPerson);
            //callerIdContext.SaveChanges();


            var person = (from PhoneNumber in callerIdContext.PhoneNumberSet 
                          where PhoneNumber.Number=="2104171901"
                          select PhoneNumber.CallingPerson
                          ).FirstOrDefault();

            //var mitsos = (from callerPerson in callerIdContext.CallingPersonSet
            //              where callerPerson.Name == "mitsos"
            //              select callerPerson).FirstOrDefault();
            //mitsos.Calls.Add(new Call() { CallingNumber = "2104122858", Notes = "bourou bourou"});
            //callerIdContext.SaveChanges();


            //var calls = (from callerPerson in callerIdContext.CallingPersonSet
            //             where callerPerson.Name == "mitsos"
            //             select callerPerson).FirstOrDefault()?.Calls;



        }
    }
}

using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using pipelines_dotnet_core.Controllers;
using pipelines_dotnet_core.Models;
using Xunit;

namespace pipelines_dotnet_core.Tests
{
    public class HomeControllerTests
    {
        [Fact]
        public void Index_ReturnsView()
        {
            var controller = new HomeController();

            var result = controller.Index();

            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public void Privacy_ReturnsView()
        {
            var controller = new HomeController();

            var result = controller.Privacy();

            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public void Error_UsesCurrentActivityId()
        {
            using (var activity = new Activity("test-request").Start())
            {
                var controller = CreateController();

                var result = Assert.IsType<ViewResult>(controller.Error());
                var model = Assert.IsType<ErrorViewModel>(result.Model);

                Assert.Equal(activity.Id, model.RequestId);
            }
        }

        [Fact]
        public void Error_UsesTraceIdentifierWhenNoActivityIsActive()
        {
            var previousActivity = Activity.Current;

            try
            {
                Activity.Current = null;
                var controller = CreateController();

                var result = Assert.IsType<ViewResult>(controller.Error());
                var model = Assert.IsType<ErrorViewModel>(result.Model);

                Assert.Equal(controller.HttpContext.TraceIdentifier, model.RequestId);
            }
            finally
            {
                Activity.Current = previousActivity;
            }
        }

        private static HomeController CreateController()
        {
            return new HomeController
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        TraceIdentifier = "request-trace-id"
                    }
                }
            };
        }
    }
}

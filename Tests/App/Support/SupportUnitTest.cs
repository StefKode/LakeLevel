using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using LakeLevel.Support;

/// <summary>
/// Tests scheduler timing and application version extraction.
/// </summary>
namespace LakeLevel.Tests.Support;

/// <summary>scheduling.</summary>
[Trait("Env", "Actions")]
public class SupportUnitTests
{
     /// <summary>Checks trigger boundaries against a controlled clock.</summary>
     [Theory(DisplayName = "Scheduler Time Test")]

     // (5.12.) LAST_00:55-->TRIG_01:00-->CUR_01:05
     [InlineData(true,  "01:00:00", "2026-12-05T00:55:00Z", "2026-12-05T01:05:00Z")]
     
     // (5.12.) LAST_00:55-->TRIG_01:00|CUR_01:00
     [InlineData(true,  "01:00:00", "2026-12-05T00:55:00Z", "2026-12-05T01:00:00Z")]

     // (4.12.) LAST_23:55-->(5.12.)-->TRIG_00:05-->CUR_00:10
     [InlineData(true,  "00:05:00", "2026-12-04T23:55:00Z", "2026-12-05T00:10:00Z")]

     // (4.12.) LAST_23:55-->(5.12.)-->CUR_00:04-->TRIG00:05
     [InlineData(false, "00:05:00", "2026-12-04T23:55:00Z", "2026-12-05T00:04:00Z")]
     
     // (5.12.) LAST_01:00|TRIG_01:00-->CUR_01:10
     [InlineData(false, "01:00:00", "2026-12-05T01:00:00Z", "2026-12-05T01:10:00Z")]

     // (5.12.) LAST_00:55-->CUR_01:05-->TRIG_03:00
     [InlineData(false, "03:00:00", "2026-12-05T00:55:00Z", "2026-12-05T01:05:00Z")]
    public async Task Scheduler_timeCheck(bool trig,
                                          string trigT,
                                          string lastT,
                                          string curT)
     {
          // Virtual Time
          var vclock = new FakeTimeProvider();
          // init LAST TIME
          vclock.AdjustTime(DateTimeOffset.Parse(lastT));

          // Settings and Scheduler
          var options = Options.Create(new SchedulerSettings
          {
               ReadingAt = trigT,
               SchedulerResolution_s = 5,
               AlwaysTrigger = false
          });
          // Construction captures the previous polling time from the fake clock.
          var scheduler = new Scheduler(options, vclock);

          // Test
          // advance to CURRENT TIME
          vclock.AdjustTime(DateTimeOffset.Parse(curT));
          Assert.Equal(trig, scheduler.CheckTrigger());
     }

     /// <summary>Checks that the polling delay completes at the configured interval.</summary>
     [Fact(DisplayName = "Scheduler WaitAsync")]
     public async Task Scheduler_WaitAsync()
     {
          // Virtual Time
          var vclock = new FakeTimeProvider();
          // init LAST TIME
          vclock.AdjustTime(DateTimeOffset.UtcNow);

          // Settings and Scheduler
          var options = Options.Create(new SchedulerSettings
          {
               ReadingAt = "00:00:00",
               SchedulerResolution_s = 10,
               AlwaysTrigger = false
          });
          var scheduler = new Scheduler(options, vclock);

          // put the wait function on a task
          // check that there is no immediate completion
          Task task = scheduler.WaitAsync();
          Assert.False(task.IsCompleted);

          // advance time closely before the trigger point
          // check no premature completion
          vclock.Advance(TimeSpan.FromSeconds(9));
          Assert.False(task.IsCompleted);

          // Advance the fake clock; the timeout below uses real time to catch a stuck wait.
          vclock.Advance(TimeSpan.FromSeconds(1));
          // make sure task is completed (timeout if not)
          await task.WaitAsync(TimeSpan.FromSeconds(2));

          // check task completed
          Assert.True(task.IsCompletedSuccessfully);
     }

    [Theory(DisplayName = "Test Version determination")] 
    [InlineData("1.2.3-dev+test", "1.2.3-dev")] 
     public void Version_Test(string fullVersion, string targetVersion)
     {
          var version = AppVersion.Get(() => fullVersion);
          Assert.Equal(version.Version, targetVersion);
          Assert.Equal(version.FullVersion, fullVersion);
     } 
}

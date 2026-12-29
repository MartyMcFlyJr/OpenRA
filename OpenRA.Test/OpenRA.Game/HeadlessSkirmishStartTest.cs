#region Copyright & License Information
/*
 * Copyright (c) The OpenRA Developers and Contributors
 * This file is part of OpenRA, which is free software. It is made
 * available to you under the terms of the GNU General Public License
 * as published by the Free Software Foundation, either version 3 of
 * the License, or (at your option) any later version. For more
 * information, see COPYING.
 */
#endregion

using NUnit.Framework;

namespace OpenRA.Test
{
	[TestFixture]
	[Category("Integration")]
	sealed class HeadlessSkirmishStartTest
	{
		[TestCase(TestName = "Headless skirmish map initializes MapStartingLocations without WorldRenderer.")]
		public void SkirmishStartsWithoutWorldRenderer()
		{
			using var runner = HeadlessWorldRunner.StartMap("cnc", "a-new-winter.oramap");
			var world = runner.World;

			Assert.That(world.LocalPlayer, Is.Not.Null);
			Assert.That(world.LocalPlayer.HomeLocation, Is.Not.EqualTo(CPos.Zero));
			runner.TickTo(10);
			Assert.That(world.WorldTick, Is.GreaterThanOrEqualTo(10));
		}
	}
}

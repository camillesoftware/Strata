# Strata · Botany

From the planet, select a location and choose **Survey this region → Plants**. No resident or settlement is needed. Each regional cell covers one square kilometre.

## Read a landscape

1. Choose **Growing here** for the local wild population, ranked by ground cover. Choose **Farmable here** for crops ranked by normal productivity. The **All plants** list and the 18 groups let you inspect unsuitable plants too. A selection outside the current filter stays available for comparison.
2. Switch between **Habitat fit** and **Wild presence**. The first shows where a species could thrive. The second colours only established populations, including any local trials that have changed them. Crops that require cultivation do not appear in the wild.
3. Choose **Annual yield** or a season, then **Best location**. Shift-click another point to pin it. The inspector compares the two sites with the same plant, weather and time period. The yield colours rescale to each map's maximum. Use the numbers to compare maps.
4. Compare normal weather, drought, wet conditions and frost. Weather changes output and growth in trials. Baseline habitat uses the regional climate. A seasonal zero can mean the plant has no harvest in that season.
5. Select **Local trial**. In spring, plant a suitable crop and advance a season or a year. Clear the plot to leave it fallow. The wild populations advance alongside a separate one-worker test plot. Reset this cell restores its initial state.

When comparing wheat and millet, look for shallow sandy soil or water stress. For orchard maturation, plant apple and advance a year at a time. For wild succession, try a wooded cell, advance under drought and then return to normal weather.

## Catalogue and rules

The catalogue contains 180 named profiles. Of these, 52 require cultivation, 75 are wild only and 53 can occur in either setting. The CSV uses Farm, Wild and Both for these categories. The names refer to real plants or familiar crop groups. The numerical traits, uses and hazard tags are fictional game settings.

- Wheat, barley, oats, rye, millet and beans use the prototype farming rules. Apple takes the prototype's Fruit profile. Their suitable-cell counts and aggregate normal and drought yields are checked against the 80,000-cell Edrin rift survey.
- Habitat checks use summer heat, water availability, soil, slope, flooding and habitat-specific limits. Marine plants need shallow water, mangroves need low coasts and marsh plants need wet land or shallow fresh water. Water habitats have special depth rules. Different groups respond to canopy cover.
- Annual production is the mature monthly rate multiplied by 12. Local seasons divide this output around each plant's peak month. Timber has an even seasonal split. Food uses game rations per worker. Other products have separate game units. These are potential outputs under full use of suitable ground.
- Weather is a scenario. Drought applies the prototype's 0.35 weather factor with species sensitivity and local water buffering. A wet year can help a dry site and hurt a flood-prone one.
- Seed pressure combines world seed, regional cell coordinates and plant identity. Wild populations share finite cover, compete for light, age, set seed, die and recolonize from seed banks or nearby patches. The trial advances only the selected cell. Its surroundings supply seed from their initial populations.
- Test plots track maturity, harvest and fertility. Cereals cost 12 fertility points per year. Pulses restore up to 13 and fallow restores up to 23. Three cereal years force a break. Apple production reaches its full rate after four completed years.

## Scope

In the Villages edition the workshop also reconstructs local vegetation from recorded months. From a region open **Workshop → History and scenarios → Nature → Run natural history**. Choose **Woodland** or **Selected cell** as the source, start **New trial**, advance 360 days and select a month in **Monthly accounts**. Compare the last completed season at that date with a different rainfall setting on the same land. Each 90-day season uses the rain received, days below 5 mm, average stored water and fire exposure. Inspecting an old month cannot use later weather.

At year 10, 100 matched woodland cells averaged 91.23% cover under ordinary rainfall and 30.08% at 15% of ordinary rainfall. The dominant species differed in 70 pairs. Run `dotnet run --project tools/NatureChecks -c Release` to repeat the check. Results describe this sample. Surrounding seed sources remain at baseline. Founding still uses the natural run's standing wood. The species display creates no settlement goods or extra checkpoint data.

This release keeps test plots and wild changes in memory for the current regional preview. Switching to Planet and back retains them. Replacing the region or closing the application discards them. Reopening a saved physical survey reconstructs its initial vegetation. No save format has changed. Settlement stocks, resident food, long-term history, plant diseases and genetic evolution are outside these local trials.

Run `dotnet run --project tools/BotanyChecks -c Release` for catalogue, compatibility, ecological and harvest checks. Append `-- --catalogue new-filename.csv` to export the catalogue to a new file.
